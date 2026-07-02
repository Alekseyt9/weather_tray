# Yandex Weather Tray

Windows tray application that shows a native monthly weather calendar based on Yandex Weather data.

## Features

- Tray icon with a popup weather panel.
- Monthly calendar view with day/night temperatures.
- Weather condition icons parsed from Yandex Weather.
- Hourly refresh with local cache in `%APPDATA%\YandexWeatherTray`.
- Current-user Windows startup registration.

## Build

```powershell
$env:MSBuildEnableWorkloadResolver='false'
dotnet publish .\YandexWeatherTray\YandexWeatherTray.csproj -c Release -r win-x64 --self-contained false
```

The published app is created under:

```text
YandexWeatherTray\bin\Release\net6.0-windows\win-x64\publish\
```
