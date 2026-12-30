
for /f %%a in ('dir ..\..\..\UpdateVersionInfo.exe /s /b') do ( copy "D:\GitWare\Apps\UpdateVersionInfo\UpdateVersionInfo\bin\Release\net11.0\win-x64\publish\UpdateVersionInfo.exe" %%a /y )
for /f %%a in ('dir ..\..\..\UpdateVersionInfoMaui.exe /s /b') do ( copy "D:\GitWare\Apps\UpdateVersionInfo\UpdateVersionInfo\bin\Release\net11.0\win-x64\publish\UpdateVersionInfo.exe" %%a /y )
