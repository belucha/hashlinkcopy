@echo off
dotnet publish ./backuptool.csproj --runtime win-x64   --configuration Release /p:DebugType=none --output ./deploy/ -p:PublishSingleFile=true --self-contained false
dotnet publish ./backuptool.csproj --runtime linux-x64 --configuration Release /p:DebugType=none --output ./deploy/ -p:PublishSingleFile=true --self-contained false
pause
