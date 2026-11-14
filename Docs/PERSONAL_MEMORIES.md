# Личные вещи диспетчерской

**Текущее состояние:** по просьбе команды все три фотографии временно убраны вместе с рамками и коллайдерами. Изображения и раскладка `AddPhotographs` сохранены для будущего арта. Шахматный уголок остаётся. Старое сохранение с осмотром фотографии возвращается к рабочему столу. Размещения фотографий ниже описывают сохранённый вариант, который сейчас не создаётся.

`StationMemoryProps.Prepare` добавляет статичные предметы при инициализации комнаты, не пересобирая авторские сцены. Повторная инициализация защищена корневым объектом `Personal memories`. Меши объединены по материалу; отдельные коллайдеры сохраняют осмотр. Временные материалы и меши принадлежат комнате и очищаются вместе с ней.

- Слева — столик 82 × 78 см высотой 79,25 см со стационарной шахматной доской и небольшим зелёным светильником. Два деревянных стула по сторонам игроков, высота сиденья 46,25 см. Кони смотрят вперёд от своей стороны доски. Позиция из BND (2200) — agamsharma (2310), 10+0, после `13...Bd7`, ход белых. После `2.exd5 Qxd5` обе снятые пешки стоят рядом с доской: чёрная у белых, белая у чёрных. Часы по предоставленному референсу: бордовый клиновидный корпус с настоящим верхним проёмом, тёмными внутренними стенками и дном; белая качель с наклонными фасками опускается в проём. Дисплей находится в наклонной плоскости самого корпуса. Под ним синяя полоса четырёх кнопок со значками минуса, плюса, пуска/паузы и подтверждения. Цифры сегментные, геометрические. Надпись «2010» отсутствует. Декоративные надписи `10+0` и `II` с корпуса удалены; контроль 10+0 остаётся условием партии. Дисплеи обращены к доске, левое/правое показания согласованы со сторонами игроков после разворота корпуса на 180°. Часы на паузе: белые `08:41`, чёрные `09:35`, показания взяты из PGN. Stockfish 17.1 на глубине 27 оценил позицию в `+1,06` со стороны белых. Движок использован только для подготовки позиции и не входит в игру. [Партия](https://lichess.org/llcmuVWs), [исходный PGN](Chess/BND-agamsharma-llcmuVWs.pgn), [параметры анализа и FEN](Chess/position-analysis.json).
- На рабочем столе — семейная фотография, отпечаток 32 × 21,33 см.
- На верхней полке — рыбалка с Кремнем, 34 × 22,67 см.
- На левой стене — праздник на станции, 53 × 35,33 см; внешность троих совпадает с исходным листом портретов досье.

Нажатие приближает камеру. Точка осмотра шахмат поддерживает сохранение/восстановление и русские/английские подписи. Изображения освещаются сценой с дополнительным заполнением теней на отпечатках и проходят проверку глубины; прозрачного стекла нет.

Это первый визуальный вариант, который художник может заменить по тем же путям. Имена родственников, даты, ответы на вопросы мимика и конкретная сюжетная связь предметов пока не установлены. Лицо диспетчера на личных фотографиях скрыто. Наличие фотографии не является программной проверкой личности по радио.

## Растровые ассеты

Сгенерированы встроенным инструментом imagegen; затем оригиналы без редактирования скопированы в проект:

- `Assets/_Game/Resources/Art/FamilyMemory.png`
- `Assets/_Game/Resources/Art/FishingMemory.png`
- `Assets/_Game/Resources/Art/StationCelebration.png`

Разрешение каждого: 1536 × 1024, пропорции 3:2, sRGB, mipmaps, Clamp. Существующий `ExpeditionPortraits.png` использован как ссылка на внешность для рыбалки и праздника.

### Prompts

**FamilyMemory**

> Use case: photorealistic-natural. Asset type: landscape 3:2 family snapshot texture in a remote station video game. A quiet ordinary candid family photo: a brown-haired woman in her thirties and a child around eight with a male parent seen from behind, sitting on a lakeside jetty in warm summer afternoon light. No identifiable face for the man. Modest late 1990s clothing, faded analogue film colors, slight grain. Feels personal and unposed. Flat edge-to-edge photograph, NO frame, NO border, NO text, no watermark. No sinister elements.

**FishingMemory**

> Use case: photorealistic-natural. Asset type: landscape 3:2 old fishing snapshot texture for a remote research station game. Reference sheet is identity reference, use ONLY the man at RIGHT: Viktor,46, brown moustache and wireframe glasses. Viktor and another adult male friend wearing a cap seen from back/three-quarter back are fishing from a pebbly cold mountain lake shore, holding simple rods, sitting beside a battered metal tea flask. Quiet overcast late summer, wool sweaters, ordinary candid 1990s analogue snapshot, muted natural colors. Viktor's face recognizable, friend's face hidden. Flat edge-to-edge photograph, no frame, no border, no text, no watermark, no horror effects.

**StationCelebration**

> Use case: photorealistic-natural. Asset type: landscape 3:2 photograph texture for a worn framed snapshot in a remote Russian research station game. Reference image: identity reference sheet, left Ilya age34 dark short hair, center Anna age31 short brown bob, right Viktor age46 brown moustache and glasses. Create a candid old film snapshot of these THREE coworkers together celebrating inside a humble mountain station kitchen. Anna wears a slightly crooked paper party cone, Ilya holding a simple homemade cake, Viktor laughing with tea mug. Warm tungsten light, muted faded film, believable candid not posed headshots. Chest-up three people clearly visible. Flat edge-to-edge image only, no frame, no border, no text, no watermark. Preserve their recognizable facial identities from reference. This is an ordinary happy memory, no horror effects.

## Проверка

`Signal.Editor.SmokeTest.Run -signal-art-review` проверяет осмотр шахмат и сохраняет отдельные кадры `chess-art-review.png`, `family-photo-art-review.png`, `fishing-photo-art-review.png`, `party-photo-art-review.png` и виды уголка `chess-corner-art-review.png` / часов `chess-clock-art-review.png` в `Builds/SmokeTest` вместе с прежними видами схемы и окна.

После временного удаления фотографий кадры `*-photo-art-review.png` показывают освобождённые места, а проверка осмотра выполняется для шахмат.
