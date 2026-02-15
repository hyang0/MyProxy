MyProxy
=======

一个使用 C# 实现的简单 HTTP/HTTPS 代理服务器示例，基于 .NET 控制台程序。

功能特性
--------
- 支持 HTTP 请求转发
- 支持 HTTPS CONNECT 隧道
- 异步处理多个客户端连接
- 可通过命令行参数指定监听端口（默认 8080）

环境要求
--------
- .NET SDK（项目当前 TargetFramework: net10.0，可根据实际环境调整）

编译与运行
----------
在项目根目录执行：

```powershell
dotnet build
```

启动代理服务器（默认端口 8080）：

```powershell
dotnet run
```

指定监听端口，例如 8888：

```powershell
dotnet run -- 8888
```

客户端使用示例
--------------
以 curl 为例，通过代理访问 HTTP：

```powershell
curl.exe -I -x http://localhost:8888 http://www.example.com
```

通过代理访问 HTTPS：

```powershell
curl.exe -I -x http://localhost:8888 https://www.example.com
```

你也可以在浏览器或其他工具中将 `HTTP` / `HTTPS` 代理设置为 `localhost:<端口>` 来测试。

目录结构说明
------------
- `Program.cs`：代理服务器主程序入口，包含监听与转发逻辑
- `MyProxy.csproj`：项目配置文件
- `bin/`、`obj/`：构建输出与中间文件目录（建议在版本控制中忽略）

