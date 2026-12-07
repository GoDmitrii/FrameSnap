# FrameSnap

Программа для Windows: запись экрана со звуком компьютера и микрофона, скриншоты с рисованием и копированием в буфер.

Готовый установщик: [FrameSnap-Setup.exe](dist/FrameSnap-Setup.exe). На странице файла нажмите **Download raw file**.

Возможности: запись монитора или области, пресеты до 4K, работа в трее, настраиваемые горячие клавиши, автозапуск, рамка записи и мини-панель, исключённые из захвата. Редактор скриншотов поддерживает рисунки, перемещение и изменение размера области.

## Сборка

Нужна Windows 10 версии 2004 или новее (64 бита). Используется компилятор .NET Framework из Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

NAudio 1.10.0 включён как зависимость и встраивается в EXE. Его лицензия находится в `NAudio-LICENSE.txt`.

Для записи нужен `tools/ffmpeg.exe`. Загрузка:

```powershell
powershell -ExecutionPolicy Bypass -File .\install-ffmpeg.ps1
```

Для сборки установщика нужен Inno Setup 6.4.3 с `ISCC.exe` в `tools/inno/tools/`. Затем:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

Исходники находятся в `src/`, проверки — в файлах `*Test.cs` и `*Tests.cs`. Инструкция пользователя — в `README.txt`.

Записи, тестовые изображения и скачанные инструменты исключены из Git. В `dist/` включён готовый установщик; остальные EXE не отслеживаются.
