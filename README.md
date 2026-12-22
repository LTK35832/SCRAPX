# SCRAPX 0.1.0 (этап 1)

Нативная утилита для игроков RUST: C# / .NET 8 / WPF / MVVM, без WebView и Electron.

**Состояние:** это демо-основа. Реализована вкладка GRAPHICS на демонстрационных данных; остальные разделы показывают «THIS SECTION IS UNDER DEVELOPMENT».

## Изоляция от игры
SCRAPX не читает и не меняет файлы RUST, конфиги, память процесса, не взаимодействует с Easy Anti-Cheat. Кнопки IMPORT/EXPORT/APPLY сейчас ничего не пишут на диск. Это не гарантия защиты от блокировок.

## Сборка
`dotnet build src/SCRAPX/SCRAPX.csproj` (Windows, .NET 8 SDK) или GitHub Actions (`.github/workflows/build.yml`).

## Замена графики
Шрифт: `Themes/Fonts.xaml` · иконки: `Themes/Icons.xaml` · логотип и баннер: `Themes/Brand.xaml` · цвета: `Themes/Colors.xaml`. Файлы кладутся в `src/SCRAPX/Assets/`.

## Производительность
Нет фоновых таймеров, опросов и анимаций. Замеры RAM/CPU ещё не проводились.
