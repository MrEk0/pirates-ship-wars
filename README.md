# Pirates Ship Wars

Офлайн-пошаговая 2D-тактика для двух флотов на поле 12 × 7. На этапе M1 можно провести полный матч за обе стороны на одной карте. Бот и генерация карт запланированы на M2.

## Запуск в Unity

1. Откройте корневую папку проекта в Unity **6000.3.19f1**. Версия указана в [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Подождите, пока завершится компиляция.
2. Выберите **Pirates Ship Wars → Open MainMenu** или откройте [MainMenu.unity](Assets/PiratesShipWars/Scenes/MainMenu.unity).
3. Нажмите **Play** в Unity, затем **Тестовый бой** в Game View. Откроется [Battle.unity](Assets/PiratesShipWars/Scenes/Battle.unity). Жёлтое кольцо отмечает активный корабль. Буквы Ш, Ф и Г над судами обозначают класс, число рядом показывает HP.
4. Выберите голубую клетку для движения или вражеский корабль для атаки. Подтвердите повторным нажатием или кнопкой справа. Другой выбор заменит предыдущий. Для перестановки выберите второй корабль в верхней очереди своей стороны.
5. Без выбранной цели можно укрепиться. Кнопка **Завершить ход** передаёт управление другой стороне. Через **Пауза** можно сдаться. В конце матча выберите **Реванш** или **В меню**.

В Editor кнопка **Отладка** открывает ввод seed, изменение HP и режим попаданий. Для повторения партии введите прежний seed и нажмите **Начать заново**, затем повторите действия обеих сторон. При seed `7` первыми ходят синие, при `0` — красные. Новая партия сбрасывает тестовые подмены. Геометрия карты в M1 постоянная.

## Проверки

В **Window → General → Test Runner** запустите **Run All** отдельно во вкладках **EditMode** и **PlayMode**. В EditMode проверяются правила и [настройки боя](Assets/PiratesShipWars/Configs/Rules/BattleRules.asset). В PlayMode [BattleViewTests](Assets/PiratesShipWars/Tests/PlayMode/BattleViewTests.cs) проводят партию на 31 ход через интерфейс. Отчёты можно экспортировать в исключённую из Git папку `TestResults/`.

Для надписей на Canvas используйте **TextMeshProUGUI**, для ссылок в коде — **TMP_Text**, для полей ввода — **TMP_InputField**. Проверяйте кириллицу и размеры подписей в Game View. Правила работы собраны в [AGENTS.md](AGENTS.md).

## Проект

Код, тесты и ресурсы игры находятся в [Assets/PiratesShipWars](Assets/PiratesShipWars). Пакеты закреплены в [manifest.json](Packages/manifest.json) и [packages-lock.json](Packages/packages-lock.json). Для M0 используются URP 17.3.0 с Renderer2D, Input System 1.19.0, uGUI 2.0.0 и Unity Test Framework 1.6.0.

Для первого APK потребуется добавить к этой версии Editor через Unity Hub модуль **Android Build Support** с **Android SDK & NDK Tools** и **OpenJDK**. Перед сборкой проверьте профиль Android, порядок сцен MainMenu → Battle и обе горизонтальные ориентации. Минимальную версию Android и устройства предстоит согласовать.

[План MVP](Docs/MVP-Plan.md) · [Результаты M0](Docs/M0-Report.md) · [Ход M1](Docs/M1-Report.md)

Графика Kenney Pirate Pack используется с [лицензией CC0](Docs/ThirdParty/Kenney-PiratePack-LICENSE.txt). Шрифт Liberation Sans входит в ресурсы TextMeshPro и распространяется по [лицензии OFL](Assets/PiratesShipWars/Art/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).
