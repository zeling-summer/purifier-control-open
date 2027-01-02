using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace MiPurifierNext
{
    public sealed class TempSnapshot
    {
        public double? Cpu;
        public double? Gpu;
        public double? Combined;
        public double? Filtered;
        public double? SlowFiltered;
        public double? GpuLoad;
        public string CpuSource = "unavailable";
        public string GpuSource = "unavailable";
        public bool SkipGpu;
        public DateTime Timestamp;
    }

    public sealed class AvgSample
    {
        public double? Last;
        public double? Average;
        public int Samples;
    }

    public static class Sensors
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct FileTime { public uint Low; public uint High; }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

        [StructLayout(LayoutKind.Sequential)]
        private struct NvmlUtil { public uint Gpu; public uint Memory; }

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlShutdown();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlDeviceGetCount_v2(out uint count);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtil util);

        private static readonly object Gate = new object();
        private static ulong _lastIdle, _lastKernel, _lastUser;
        private static bool _hasCpuBaseline;
        private static PerformanceCounter[] _thermalCounters;
        private static double _cpuBackoffAt;
        private static double? _lastCpu;
        private static double _lastCpuMono = -1;
        private static double? _lastGpu;
        private static double _lastGpuMono = -1;
        private static double? _lastGpuUtil;
        private static double _lastGpuUtilMono = -1;
        private static double _smiBackoffAt;
        private static double _nvmlRetryAtMono;
        private static bool _nvmlInitialized;
        private static IntPtr[] _nvmlDevices;
        private static string _smiPath;
        private static bool _smiChecked;

        private static readonly List<Stamp> TempHist = new List<Stamp>();
        private static readonly List<Stamp> SlowHist = new List<Stamp>();
        private static readonly List<Stamp> LoadHist = new List<Stamp>();
        private static readonly List<Stamp> GpuUtilHist = new List<Stamp>();

        private struct Stamp { public double At; public double V; }

        private static double NowMono()
        {
            return PolicyEngine.MonotonicSec();
        }

        public static void ResetHistory()
        {
            lock (Gate)
            {
                TempHist.Clear(); SlowHist.Clear(); LoadHist.Clear(); GpuUtilHist.Clear();
            }
        }

        private static double? GetCpuLoadOnce()
        {
            FileTime idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user)) return null;
            ulong i = ((ulong)idle.High << 32) | idle.Low;
            ulong k = ((ulong)kernel.High << 32) | kernel.Low;
            ulong u = ((ulong)user.High << 32) | user.Low;
            if (!_hasCpuBaseline)
            {
                _lastIdle = i; _lastKernel = k; _lastUser = u; _hasCpuBaseline = true;
                return null;
            }
            if (i < _lastIdle || k < _lastKernel || u < _lastUser)
            {
                _lastIdle = i; _lastKernel = k; _lastUser = u;
                return null;
            }
            ulong dIdle = i - _lastIdle;
            ulong dKernel = k - _lastKernel;
            ulong dUser = u - _lastUser;
            _lastIdle = i; _lastKernel = k; _lastUser = u;
            ulong total = dKernel + dUser;
            if (total == 0) return 0;
            double pct = (double)(total - dIdle) * 100.0 / total;
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;
            return Math.Round(pct, 1);
        }

        public static AvgSample UpdateCpuLoad(int windowSec)
        {
            lock (Gate)
            {
                double now = NowMono();
                double? v = GetCpuLoadOnce();
                if (v.HasValue) LoadHist.Add(new Stamp { At = now, V = v.Value });
                Trim(LoadHist, now, windowSec);
                return MakeAvg(LoadHist, v);
            }
        }

        public static AvgSample UpdateGpuUtil(int windowSec)
        {
            lock (Gate)
            {
                double now = NowMono();
                double? v = (!_lastGpuUtil.HasValue ||
                             (NowMono() - _lastGpuUtilMono) > 60) ? (double?)null : _lastGpuUtil;
                if (v.HasValue) GpuUtilHist.Add(new Stamp { At = now, V = v.Value });
                Trim(GpuUtilHist, now, windowSec);
                return MakeAvg(GpuUtilHist, v);
            }
        }

        private static void Trim(List<Stamp> list, double now, int windowSec)
        {
            while (list.Count > 0 && (now - list[0].At) > windowSec) list.RemoveAt(0);
        }

        private static AvgSample MakeAvg(List<Stamp> list, double? last)
        {
            if (list.Count == 0) return new AvgSample { Last = last, Average = null, Samples = 0 };
            double sum = 0;
            for (int i = 0; i < list.Count; i++) sum += list[i].V;
            return new AvgSample
            {
                Last = last,
                Average = Math.Round(sum / list.Count, list == GpuUtilHist ? 0 : 1),
                Samples = list.Count
            };
        }

        private static double? ReadCpuTempCore()
        {
            if (_thermalCounters == null || _thermalCounters.Length == 0)
            {
                List<PerformanceCounter> list = new List<PerformanceCounter>();
                try
                {
                    PerformanceCounterCategory cat = new PerformanceCounterCategory("Thermal Zone Information");
                    string[] names = cat.GetInstanceNames();
                    if (names == null || names.Length == 0) names = new string[] { "\\_SB.ECTZ", "\\_TZ.TZ00" };
                    for (int i = 0; i < names.Length; i++)
                    {
                        PerformanceCounter pc = null;
                        try
                        {
                            pc = new PerformanceCounter("Thermal Zone Information", "Temperature", names[i]);
                            pc.NextValue();
                            list.Add(pc);
                            pc = null;
                        }
                        catch (Exception ex)
                        {
                            AppLog.DebugThrottled("cpu-counter", "读取 Thermal Zone 计数器失败：" + ex.Message, 300);
                            if (pc != null) { try { pc.Dispose(); } catch { } }
                        }
                    }
                }
                catch (Exception ex) { AppLog.DebugThrottled("cpu-counter-cat", "枚举 Thermal Zone 计数器失败：" + ex.Message, 300); }
                _thermalCounters = list.ToArray();
            }
            double best = double.MinValue;
            for (int i = 0; i < _thermalCounters.Length; i++)
            {
                try
                {
                    double kelvin = _thermalCounters[i].NextValue();
                    if (kelvin <= 0) continue;
                    double c = kelvin - 273.15;
                    if (c < -40 || c > 200) continue;
                    if (c > best) best = c;
                }
                catch (Exception ex) { AppLog.DebugThrottled("cpu-counter-read", "读取 CPU 温度计数器失败：" + ex.Message, 300); }
            }
            return best == double.MinValue ? (double?)null : Math.Round(best, 1);
        }

        internal static double CpuProbeBackoffSeconds(bool hasCounters)
        {
            // 枚举不到 Thermal Zone 计数器时退避 5 分钟，避免每 30 秒重新枚举性能计数器类别；有计数器时仍 30 秒重试。
            return hasCounters ? 30 : 300;
        }

        internal static double NextSmiProbeAt(double now, bool success)
        {
            // nvidia-smi 只是 NVML 缺失时的低频兜底：成功也退避 45 秒，失败 60 秒。
            return now + (success ? 45 : 60);
        }

        private static double? ReadCpuTemp(double offset)
        {
            double now = NowMono();
            if (now < _cpuBackoffAt) return null;
            try
            {
                double? v = ReadCpuTempCore();
                if (v.HasValue)
                {
                    _lastCpu = v.Value + offset;
                    _lastCpuMono = now;
                    return _lastCpu;
                }
            }
            catch (Exception ex) { AppLog.DebugThrottled("cpu-temp", "读取 CPU 温度失败：" + ex.Message, 300); }
            _cpuBackoffAt = now + CpuProbeBackoffSeconds(_thermalCounters != null && _thermalCounters.Length > 0);
            return null;
        }

        private static bool NvmlRead(out double temp, out double util)
        {
            temp = -1; util = -1;
            if (NowMono() < _nvmlRetryAtMono) return false;
            try
            {
                if (!_nvmlInitialized)
                {
                    if (nvmlInit_v2() != 0) { _nvmlRetryAtMono = NowMono() + 300; return false; }
                    uint count;
                    if (nvmlDeviceGetCount_v2(out count) != 0 || count == 0)
                    {
                        try { nvmlShutdown(); } catch { }
                        _nvmlRetryAtMono = NowMono() + 300;
                        return false;
                    }
                    IntPtr[] devs = new IntPtr[count];
                    for (uint i = 0; i < count; i++)
                    {
                        IntPtr h;
                        if (nvmlDeviceGetHandleByIndex_v2(i, out h) == 0) devs[i] = h;
                    }
                    _nvmlDevices = devs;
                    _nvmlInitialized = true;
                }
                double maxT = -1, maxU = -1;
                for (int i = 0; i < _nvmlDevices.Length; i++)
                {
                    IntPtr h = _nvmlDevices[i];
                    if (h == IntPtr.Zero) continue;
                    uint t;
                    if (nvmlDeviceGetTemperature(h, 0, out t) == 0 && t > 0 && t > maxT) maxT = t;
                    NvmlUtil u;
                    if (nvmlDeviceGetUtilizationRates(h, out u) == 0 && u.Gpu > maxU) maxU = u.Gpu;
                }
                if (maxT <= 0) return false;
                temp = Math.Round(maxT, 1);
                util = maxU >= 0 ? Math.Round(maxU, 0) : -1;
                return true;
            }
            catch
            {
                _nvmlRetryAtMono = NowMono() + 300;
                return false;
            }
        }

        private static string FindSmi()
        {
            if (_smiChecked) return _smiPath;
            _smiChecked = true;
            string[] candidates = new string[]
            {
                @"C:\Windows\System32\nvidia-smi.exe",
                @"C:\Program Files\NVIDIA Corporation\NVSMI\nvidia-smi.exe"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) { _smiPath = candidates[i]; return _smiPath; }
            }
            return null;
        }

        private static void ReadGpu(out double? temp, out double? util, out string source)
        {
            temp = null; util = null; source = "unavailable";
            double t, u;
            if (NvmlRead(out t, out u))
            {
                temp = t;
                if (u >= 0) util = u;
                source = "nvml";
                _lastGpuUtil = util;
                _lastGpuUtilMono = NowMono();
                return;
            }
            string exe = FindSmi();
            double now = NowMono();
            if (exe != null && now >= _smiBackoffAt)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exe,
                        "--query-gpu=temperature.gpu,utilization.gpu --format=csv,noheader,nounits");
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.CreateNoWindow = true;
                    using (Process p = Process.Start(psi))
                    {
                        string output;
                        if (!TryReadProcessOutput(p, 1500, out output))
                        {
                            _smiBackoffAt = NextSmiProbeAt(now, false);
                            return;
                        }
                        double maxT = double.MinValue, maxU = double.MinValue;
                        string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int i = 0; i < lines.Length; i++)
                        {
                            string[] parts = lines[i].Split(',');
                            if (parts.Length < 2) continue;
                            double a, b;
                            if (double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out a) && a > maxT) maxT = a;
                            if (double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out b) && b > maxU) maxU = b;
                        }
                        if (maxT != double.MinValue && maxT > 0)
                        {
                            temp = Math.Round(maxT, 1);
                            if (maxU != double.MinValue) util = Math.Round(maxU, 0);
                            source = "nvidia-smi";
                            _lastGpuUtil = util;
                            _lastGpuUtilMono = now;
                            _smiBackoffAt = NextSmiProbeAt(now, true);
                            return;
                        }
                    }
                }
                catch (Exception ex) { AppLog.DebugThrottled("gpu-smi", "读取 nvidia-smi 温度失败：" + ex.Message, 300); }
                _smiBackoffAt = NextSmiProbeAt(now, false);
            }
        }

        internal static bool TryReadProcessOutput(Process p, int timeoutMs, out string output)
        {
            output = null;
            if (p == null) return false;
            // 必须先等进程退出再同步读管道：先 ReadToEnd 会让后面的超时形同虚设。
            // nvidia-smi 的输出远小于管道缓冲区；超时则终止该次临时进程，不启用线程池。
            if (!p.WaitForExit(timeoutMs))
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
                try { p.WaitForExit(500); } catch { }
                return false;
            }
            output = p.StandardOutput.ReadToEnd();
            return true;
        }

        public static TempSnapshot GetSnapshot(AppConfig cfg, bool skipGpu, int medianWindow, int slowMedianWindow)
        {
            lock (Gate)
            {
                DateTime now = DateTime.Now;
                double mono = NowMono();
                double cpuOffset = cfg.GetNum("sensors.cpuOffsetC", 0);
                double gpuOffset = cfg.GetNum("sensors.gpuOffsetC", 0);
                int staleSec = cfg.GetInt("sensors.staleTimeoutSec", 60);
                int cpuCacheSec = cfg.GetInt("sensors.cpuCacheSec", 2);
                int gpuCacheSec = cfg.GetInt("sensors.gpuCacheSec", 2);
                string combine = cfg.GetStr("sensors.combine", "max");

                double? cpuVal = null;
                string cpuSrc = "unavailable";
                if (cpuCacheSec > 0 && _lastCpu.HasValue && (mono - _lastCpuMono) < cpuCacheSec)
                {
                    cpuVal = _lastCpu;
                    cpuSrc = "cache";
                }
                else
                {
                    cpuVal = ReadCpuTemp(cpuOffset);
                    cpuSrc = cpuVal.HasValue ? "acpi" : "unavailable";
                }
                if (!cpuVal.HasValue && _lastCpu.HasValue && (mono - _lastCpuMono) <= staleSec)
                {
                    cpuVal = _lastCpu;
                    cpuSrc = "cache";
                }

                double? gpuVal = null;
                double? gpuUtil = null;
                string gpuSrc = "unavailable";
                if (skipGpu)
                {
                    gpuSrc = "skipped";
                }
                else
                {
                    if (gpuCacheSec > 0 && _lastGpu.HasValue && (mono - _lastGpuMono) < gpuCacheSec)
                    {
                        gpuVal = _lastGpu;
                        gpuSrc = "cache";
                        gpuUtil = (_lastGpuUtil.HasValue && (mono - _lastGpuUtilMono) <= 60) ? _lastGpuUtil : null;
                    }
                    else
                    {
                        double? t, u;
                        string src;
                        ReadGpu(out t, out u, out src);
                        if (t.HasValue)
                        {
                            _lastGpu = t.Value + gpuOffset;
                            _lastGpuMono = mono;
                            gpuVal = _lastGpu;
                            gpuSrc = src;
                        }
                        else if (_lastGpu.HasValue && (mono - _lastGpuMono) <= staleSec)
                        {
                            gpuVal = _lastGpu;
                            gpuSrc = "cache";
                        }
                        if (u.HasValue) { _lastGpuUtil = u; _lastGpuUtilMono = mono; }
                        gpuUtil = (_lastGpuUtil.HasValue && (mono - _lastGpuUtilMono) <= 60) ? _lastGpuUtil : null;
                    }
                }

                double? combined = null;
                if (cpuVal.HasValue && gpuVal.HasValue)
                    combined = combine == "average" ? (cpuVal.Value + gpuVal.Value) / 2 : Math.Max(cpuVal.Value, gpuVal.Value);
                else if (cpuVal.HasValue) combined = cpuVal;
                else if (gpuVal.HasValue) combined = gpuVal;

                double? filtered = combined;
                double? slowFiltered = combined;
                if (combined.HasValue)
                {
                    if (medianWindow < 1) medianWindow = 1;
                    TempHist.Add(new Stamp { At = mono, V = combined.Value });
                    while (TempHist.Count > medianWindow) TempHist.RemoveAt(0);
                    filtered = Median(TempHist);
                    if (slowMedianWindow >= 1)
                    {
                        SlowHist.Add(new Stamp { At = mono, V = combined.Value });
                        while (SlowHist.Count > slowMedianWindow) SlowHist.RemoveAt(0);
                        slowFiltered = Median(SlowHist);
                    }
                }
                return new TempSnapshot
                {
                    Cpu = cpuVal, Gpu = gpuVal, Combined = combined,
                    Filtered = filtered, SlowFiltered = slowFiltered,
                    GpuLoad = skipGpu ? (double?)null : gpuUtil,
                    CpuSource = cpuSrc, GpuSource = gpuSrc,
                    SkipGpu = skipGpu, Timestamp = now
                };
            }
        }

        private static double? Median(List<Stamp> list)
        {
            int n = list.Count;
            if (n == 0) return null;
            double[] arr = new double[n];
            for (int i = 0; i < n; i++) arr[i] = list[i].V;
            Array.Sort(arr);
            double v = (n % 2) == 0 ? (arr[n / 2 - 1] + arr[n / 2]) / 2 : arr[n / 2];
            return Math.Round(v, 1);
        }
    }
}
