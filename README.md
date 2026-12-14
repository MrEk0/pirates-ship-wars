# Pirates Ship Wars

Офлайн-пошаговая 2D-тактика для двух флотов на поле 12 × 7. В M3 бой против бота сопровождают анимации движения, залпа и затопления. Ручной режим M1 доступен в отладке.

## Запуск в Unity

1. Откройте корневую папку проекта в Unity **6000.3.19f1**. Версия указана в [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Подождите, пока завершится компиляция.
2. Выберите **Pirates Ship Wars → Open MainMenu** или откройте [MainMenu.unity](Assets/PiratesShipWars/Scenes/MainMenu.unity).
3. Нажмите **Play** в Unity, затем **Играть против бота** в Game View. В [Battle.unity](Assets/PiratesShipWars/Scenes/Battle.unity) вы управляете синими, бот — красными. Жёлтое кольцо отмечает активный корабль. Буквы Ш, Ф и Г над судами обозначают класс, число рядом показывает HP.
4. Выберите голубую клетку для движения или вражеский корабль для атаки. Подтвердите повторным нажатием или кнопкой на панели приказов. На узком экране панель находится под полем. Другой выбор заменит предыдущий. Для перестановки выберите второй корабль в верхней очереди своей стороны.
5. Без выбранной цели можно укрепиться. Кнопка **Завершить ход** передаёт управление другой стороне. Через **Пауза** можно сдаться. В конце матча выберите **Реванш** или **В меню**.

Во время хода бота можно осматривать корабли и поставить игру на паузу. При сдаче игрок проигрывает независимо от того, кто ходит. Реванш начинает новый бой с новым seed.

Шлюп, фрегат и галеон на поле различаются одним, двумя и тремя парусами. Кружок внутри клетки показывает, что после движения останется доступная атака. Пунктир ведёт по маршруту, стрелка указывает направление залпа. Щит с галочкой у скалы показывает укрытие от выбранной атаки, щит с плюсом у HP обозначает броню. При 75% HP и ниже появляются повреждения, при 30% и ниже — дым. Пока идёт действие, отсчёт времени и приказы приостановлены. Через **Отладка → Скорость x1** можно включить ускорение x6.

Последнее поле боя с ботом сохраняется локально в PlayerPrefs под ключом `PSW.LastMap`. Запись содержит seed, версию генератора, номер попытки, признак резервной карты и все 84 клетки. Восстановление хода партии после выхода в меню в MVP не предусмотрено.

В Editor кнопка **Отладка** открывает ввод seed, изменение HP и режим попаданий. Введите seed и выберите **Бой с ботом** для воспроизведения карты или **Ручной бой M1** для управления обоими флотами на фиксированной карте. При seed `7` первыми ходят синие, при `0` — красные. Новая партия сбрасывает тестовые подмены.

## Где редактировать интерфейс

Откройте [Prefabs/UI](Assets/PiratesShipWars/Prefabs/UI) в Project. Двойной щелчок по префабу откроет его в Prefab Mode. Для настройки расположения в общем контексте откройте соответствующую сцену без запуска Play Mode.

| Что изменить | Префаб |
| --- | --- |
| Главное меню и загрузка | [MainMenu](Assets/PiratesShipWars/Prefabs/UI/MainMenu.prefab), [Loading](Assets/PiratesShipWars/Prefabs/UI/Loading.prefab) |
| Компоновка боя, таймер, кнопки, нижняя строка | [BattleHUD](Assets/PiratesShipWars/Prefabs/UI/BattleHUD.prefab) |
| Правая панель и кнопки приказов | [Orders](Assets/PiratesShipWars/Prefabs/UI/Orders.prefab) |
| Обе очереди кораблей | [FleetQueue](Assets/PiratesShipWars/Prefabs/UI/FleetQueue.prefab) |
| Поле и расположение флотов | [BattleBoard](Assets/PiratesShipWars/Prefabs/UI/BattleBoard.prefab) |
| Корабль, паруса и здоровье | [Ship](Assets/PiratesShipWars/Prefabs/Ships/Ship.prefab) |
| Эффекты попадания и промаха | [SeaEffects](Assets/PiratesShipWars/Prefabs/VFX/SeaEffects.prefab) |
| Окна паузы, результата и отладки | [PauseDialog](Assets/PiratesShipWars/Prefabs/UI/PauseDialog.prefab), [ResultDialog](Assets/PiratesShipWars/Prefabs/UI/ResultDialog.prefab), [DebugDialog](Assets/PiratesShipWars/Prefabs/UI/DebugDialog.prefab) |

Позиции судов и подсветку определяет состояние матча. [Остров и скала](Assets/PiratesShipWars/Prefabs/Map) расставляются при загрузке карты. При замене элемента сохраните его ссылки в Inspector у BattleBootstrap. Веса бота задаются в [BotWeights](Assets/PiratesShipWars/Configs/AI/BotWeights.asset) и копируются при старте матча.

## Проверки

В **Window → General → Test Runner** запустите **Run All** отдельно во вкладках **EditMode** и **PlayMode**. В EditMode проверяются игровые правила, генерация, решения бота и связи префабов. В PlayMode [BattleViewTests](Assets/PiratesShipWars/Tests/PlayMode/BattleViewTests.cs) проводят обе разновидности матча через интерфейс. На полный бой с ботом требуется около минуты. Отчёты можно экспортировать в исключённую из Git папку `TestResults/`.

Для надписей на Canvas используйте **TextMeshProUGUI**, для ссылок в коде — **TMP_Text**, для полей ввода — **TMP_InputField**. Проверяйте кириллицу и размеры подписей в Game View. Правила работы собраны в [AGENTS.md](AGENTS.md).

## Проект

Код, тесты и ресурсы игры находятся в [Assets/PiratesShipWars](Assets/PiratesShipWars). Пакеты закреплены в [manifest.json](Packages/manifest.json) и [packages-lock.json](Packages/packages-lock.json). Для M0 используются URP 17.3.0 с Renderer2D, Input System 1.19.0, uGUI 2.0.0 и Unity Test Framework 1.6.0.

Для первого APK потребуется добавить к этой версии Editor через Unity Hub модуль **Android Build Support** с **Android SDK & NDK Tools** и **OpenJDK**. Перед сборкой проверьте профиль Android, порядок сцен MainMenu → Battle и обе горизонтальные ориентации. Минимальную версию Android и устройства предстоит согласовать.

[План MVP](Docs/MVP-Plan.md) · [Результаты M0](Docs/M0-Report.md) · [Результаты M1](Docs/M1-Report.md) · [Результаты M2](Docs/M2-Report.md) · [Результаты M3](Docs/M3-Report.md)

Графика Kenney Pirate Pack используется с [лицензией CC0](Docs/ThirdParty/Kenney-PiratePack-LICENSE.txt). Шрифт Liberation Sans входит в ресурсы TextMeshPro и распространяется по [лицензии OFL](Assets/PiratesShipWars/Art/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).
