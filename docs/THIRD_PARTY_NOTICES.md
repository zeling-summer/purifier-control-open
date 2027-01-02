# 第三方声明

净控本身不捆绑以下项目的源代码、二进制或运行时依赖。以下说明用于记录协议实现与文档编写时参考的开源项目及许可证。

## Mijia Desktop

- 项目：https://github.com/ALittlePandaMan/mijia-desktop
- 核对版本：`main` 分支提交 `0e8ea44`（2026-12-28 获取）
- 许可证：MIT License，Copyright (c) 2026 Mijia Desktop contributors
- 用途：参考中国大陆米家账号扫码登录、STS 会话交换、RC4 请求签名、云端设备列表字段和离线协议测试向量；净控以 C# 和 .NET Framework 内置能力重写最小导入子集，不包含其 Rust/Tauri 应用代码。

## Xiaomi Cloud Tokens Extractor

- 项目：https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor
- 核对版本：`master` 分支提交 `c4db715`（2025-10-26 获取）
- 许可证：MIT License，Copyright (c) 2020 Piotr Machowski
- 用途：设备令牌/局域网地址字段和扫码取令牌流程的文档交叉参考；净控不调用或打包该工具。

## python-miio

- 项目：https://github.com/rytilahti/python-miio
- 许可证：GPL-3.0（净控未复制其代码，仅参考公开的协议事实：MIoT 净化器型号到 siid/piid 的映射、模式枚举与属性语义）
- 用途：本地 MIoT 净化器的属性映射参考；净控以 C# 重新实现读写，不引入其 Python 代码或运行时依赖。

## MIT License

Copyright (c) 2026 Mijia Desktop contributors
Copyright (c) 2020 Piotr Machowski

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
