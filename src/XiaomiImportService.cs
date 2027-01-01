using System;
using System.Collections.Generic;
using System.Threading;

namespace MiPurifierNext
{
    internal interface IXiaomiImportService : IDisposable
    {
        XiaomiQrChallenge Start(CancellationToken cancellationToken);
        XiaomiQrPollResult PollOnce(XiaomiQrChallenge challenge, CancellationToken cancellationToken);
        List<XiaomiImportDevice> LoadPurifiers(XiaomiCloudSession session, CancellationToken cancellationToken);
        void Reset();
    }

    internal sealed class XiaomiImportService : IXiaomiImportService
    {
        private readonly object _sync = new object();
        private int _resetVersion;
        private XiaomiQrLogin _login;
        private XiaomiCloudDirectory _directory;
        private XiaomiCloudSession _session;

        public XiaomiQrChallenge Start(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            Reset();
            XiaomiQrLogin login = new XiaomiQrLogin();
            int version;
            lock (_sync)
            {
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                _login = login;
                version = _resetVersion;
            }
            try
            {
                XiaomiQrChallenge challenge = login.Start(cancellationToken);
                lock (_sync)
                {
                    if (_resetVersion != version || !ReferenceEquals(_login, login))
                        throw new OperationCanceledException(cancellationToken);
                }
                return challenge;
            }
            catch
            {
                lock (_sync) { if (ReferenceEquals(_login, login)) _login = null; }
                try { login.Dispose(); } catch { }
                throw;
            }
        }

        public XiaomiQrPollResult PollOnce(XiaomiQrChallenge challenge, CancellationToken cancellationToken)
        {
            XiaomiQrLogin login;
            int version;
            lock (_sync)
            {
                login = _login;
                version = _resetVersion;
            }
            if (login == null) throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话已失效，请刷新二维码。");
            XiaomiQrPollResult result = login.PollOnce(challenge, cancellationToken);
            if (result != null && result.State == XiaomiQrPollState.Success && result.Session != null)
            {
                XiaomiCloudSession previous = null;
                bool stale = false;
                lock (_sync)
                {
                    if (_resetVersion != version || !ReferenceEquals(_login, login)) stale = true;
                    else
                    {
                        previous = _session;
                        _session = result.Session;
                    }
                }
                if (stale)
                {
                    result.Session.Dispose();
                    throw new OperationCanceledException(cancellationToken);
                }
                if (previous != null && !ReferenceEquals(previous, result.Session)) previous.Dispose();
            }
            return result;
        }

        public List<XiaomiImportDevice> LoadPurifiers(XiaomiCloudSession session, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            XiaomiCloudDirectory directory = new XiaomiCloudDirectory();
            XiaomiCloudDirectory previous;
            lock (_sync)
            {
                previous = _directory;
                _directory = directory;
            }
            if (previous != null) previous.Dispose();
            try
            {
                return directory.LoadPurifiers(session, cancellationToken);
            }
            finally
            {
                lock (_sync) { if (ReferenceEquals(_directory, directory)) _directory = null; }
                try { directory.Dispose(); } catch { }
            }
        }

        public void Reset()
        {
            XiaomiQrLogin login;
            XiaomiCloudDirectory directory;
            XiaomiCloudSession session;
            lock (_sync)
            {
                _resetVersion++;
                login = _login;
                directory = _directory;
                session = _session;
                _login = null;
                _directory = null;
                _session = null;
            }
            if (login != null) { try { login.Dispose(); } catch { } }
            if (directory != null) { try { directory.Dispose(); } catch { } }
            if (session != null) { try { session.Dispose(); } catch { } }
        }

        public void Dispose()
        {
            Reset();
        }
    }
}