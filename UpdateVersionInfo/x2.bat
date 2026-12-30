dotnet publish UpdateVersionInfo.csproj -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true
dotnet publish UpdateVersionInfo.csproj -c Release -r win-arm64 -p:PublishSingleFile=true --self-contained true
dotnet publish UpdateVersionInfo.csproj -c Release -r osx-x64 -p:PublishSingleFile=true --self-contained true
dotnet publish UpdateVersionInfo.csproj -c Release -r osx-arm64 -p:PublishSingleFile=true --self-contained true
