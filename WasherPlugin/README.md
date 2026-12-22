# EccentricWasherPlugin

Плагин построения 3D-модели эксцентриковой шайбы в nanoCAD 26 x64.

## Сборка

Для сборки нужны .NET SDK, пакеты ссылочных сборок .NET 6 и установленный
nanoCAD 26 x64. Откройте `WasherPlugin/WasherPlugin/WasherPlugin.sln` в
Visual Studio или выполните из корня репозитория:

```powershell
dotnet build WasherPlugin/WasherPlugin/WasherPlugin.sln -c Release
```

Если nanoCAD установлен в другом каталоге, добавьте к команде
`'-p:NanoCadBin=D:\Путь\к\nanoCAD\bin'`.

## Запуск

1. Откройте чертёж в nanoCAD.
2. Выполните `NETLOAD` и выберите
   `WasherPlugin/WasherPlugin/bin/Release/net6.0-windows/WasherPlugin.dll`.
   Сборки `WasherPlugin.Model.dll` и `WasherPlugin.Wrapper.dll` должны
   лежать рядом с ней.
3. Выполните `ECCWASHER`, задайте размеры и нажмите **Построить**.
   Модель добавляется в текущее пространство чертежа. Размеры вводятся в мм.
   Чтобы добавить фаску 45° на верхнюю кромку отверстия, включите флажок
   **Добавить фаску 45°** и укажите ширину. Ширина фаски увеличивает радиус
   входа в отверстие и равна глубине фаски.
   Чтобы дополнительно создать вид сверху, включите **Построить вид сверху**.
   Плагин добавит новый лист в этот же чертёж и поместит на него контуры и
   размеры шайбы.

## Проекты решения

- `WasherPlugin.Model` хранит параметры и проверяет их по формулам раздела 2
  проекта системы.
- `WasherPlugin.Wrapper` строит тело и добавляет его в чертёж через API nanoCAD.
- `WasherPlugin` регистрирует команду и показывает форму ввода.
- `WasherPlugin.Tests` содержит модульные проверки расчётов и валидации.

## Тесты

Модульные тесты NUnit запускаются без nanoCAD. Для запуска из корня
репозитория выполните:

```powershell
dotnet test WasherPlugin/WasherPlugin.Tests/WasherPlugin.Tests.csproj
```

Обычный запуск показывает итоговое количество и результат тестов. Чтобы
увидеть имена каждого теста в консоли, добавьте подробный вывод:

```powershell
dotnet test WasherPlugin/WasherPlugin.Tests/WasherPlugin.Tests.csproj `
  --logger 'console;verbosity=normal'
```

Для запуска из Visual Studio откройте решение и выберите
**Тест → Обозреватель тестов → Выполнить все тесты**.
