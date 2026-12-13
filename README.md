# Pirates Ship Wars

Офлайн-пошаговая 2D-тактика для двух флотов на поле 12 × 7. На этапе M0 работает переход между главным меню и пустой сценой боя. Правила боя запланированы на M1, соперник под управлением компьютера — на M2.

## Запуск в Unity

1. Откройте корневую папку проекта в Unity **6000.3.19f1**. Версия указана в [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Подождите, пока завершится компиляция.
2. Выберите **Pirates Ship Wars → Open MainMenu** или откройте [MainMenu.unity](Assets/PiratesShipWars/Scenes/MainMenu.unity).
3. Нажмите **Play** в Unity, затем **Играть против бота** в окне Game. Откроется [Battle.unity](Assets/PiratesShipWars/Scenes/Battle.unity) с кнопкой **Вернуться в меню**. На M0 пустая сцена ожидаема.
4. Вернитесь в меню и повторите переход. Остановите Play Mode.

## Проверки

В **Window → General → Test Runner** запустите **Run All** отдельно во вкладках **EditMode** и **PlayMode**. На M0 ожидаются 8 проверок сборок и порядка сцен и 1 проверка повторной навигации. Убедитесь, что оба запуска выполнили тесты и прошли без ошибок. Для локального экспорта отчётов предусмотрена исключённая из Git папка `TestResults/`.

## Проект

Код, тесты и ресурсы игры находятся в [Assets/PiratesShipWars](Assets/PiratesShipWars). Пакеты закреплены в [manifest.json](Packages/manifest.json) и [packages-lock.json](Packages/packages-lock.json). Для M0 используются URP 17.3.0 с Renderer2D, Input System 1.19.0, uGUI 2.0.0 и Unity Test Framework 1.6.0.

Для первого APK потребуется добавить к этой версии Editor через Unity Hub модуль **Android Build Support** с **Android SDK & NDK Tools** и **OpenJDK**. Перед сборкой проверьте профиль Android, порядок сцен MainMenu → Battle и обе горизонтальные ориентации. Минимальную версию Android и устройства предстоит согласовать.

[План MVP](Docs/MVP-Plan.md) и [результаты M0](Docs/M0-Report.md). Графика Kenney Pirate Pack используется с [лицензией CC0](Docs/ThirdParty/Kenney-PiratePack-LICENSE.txt).
