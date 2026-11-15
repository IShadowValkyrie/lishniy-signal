# Иллюстрированные эпилоги мимика

15 ноября 2026. Созданы встроенным инструментом **image_gen**, без CLI/API fallback. Оригиналы PNG скопированы в `Assets/_Game/Resources/Art/Endings`; растровое изображение после генерации не редактировалось. Unity импортирует их как sRGB, Clamp, без mipmaps, максимум 2048 px. UI сохраняет пропорции через ScaleToFit, не растягивает изображения.

## Кадры и выбор

| Файл PNG | Когда показывается |
|---|---|
| MimicGoodArrival | Первая половина хорошего эпилога: трое настоящих внутри |
| MimicGoodTea | Вторая половина и итог хорошего: три горячие кружки |
| MimicNeutralRooms | Первая половина нейтрального: два отдельных тёплых отсека |
| MimicNeutralWindow | Вторая половина и итог нейтрального: ожидание за запертой дверью |
| MimicBadEntry | Первый кадр плохого, если мимик вошёл на станцию |
| MimicBadOutside | Первый кадр плохого после гибели человека снаружи |
| MimicBadRadio | Заключительный кадр всех причин плохого: радио и остывшая кружка |

Короткие последние передачи идут поверх иллюстраций, по нажатию «Далее». Примерно посередине очереди происходит переход ко второму изображению; после последней передачи на нём появляется название категории и краткий итог. Текущая реплика уже входит в сохранение, поэтому загрузка восстанавливает и соответствующий кадр. Изменение изображения мягко проявляется за 450 мс; сами события автоматически не продвигаются.

## Референсы

- `Resources/Art/ExpeditionPortraits.png`: внешность Ильи (слева), Анны (по центру) и Виктора (справа). Только для кадра хорошего возвращения, где все трое действительно внутри.
- `Builds/ArtReview/DeskShadowFix/room-shadows-fixed.png`: материалы и свет диспетчерской, три монитора, радио, деревянный стол, три вертикальных оконных пролёта, каньон и одиночная мачта.
- GoodArrival служил дополнительным стилевым референсом для GoodTea; NeutralRooms — для NeutralWindow и BadOutside; GoodTea — для холодного BadRadio.

Лица неопределённых контактов в нейтральной скрыты матовым стеклом. В плохом проникновении фигура показана со спины, с капюшоном: кадр подходит любой копируемой личности. В плохой потере человек полностью накрыт, конкретная жертва определяется сценарием. Природа мимика визуально не раскрывается.

## Задания генератору

Ниже сохранён финальный набор заданий в нормализованной форме: общее требование применяется к каждому пункту вместе с его конкретной сценой. Изображения генерировались отдельными вызовами, не общим коллажем.

### Общее

Use case: illustration-story. Asset: one single fullscreen landscape 16:9 cinematic narrative-game ending illustration. Detailed restrained painterly realism, fine visible brush texture, blue-grey snow and weathered station materials versus tungsten amber. References are for identity/environment/style as specified, not edit targets. Lower 18 percent quiet and dark for UI captions added in-game. No typography, readable labels, titles, numbers, UI, logos, collage, borders, monsters, alien reveal or gratuitous gore.

### MimicGoodArrival

Use the three expedition portraits as identity reference ONLY: Ilya left, Anna middle, Viktor right; dispatcher screenshot as environment reference. After all three genuine crew have already been safely admitted one at a time, show all THREE together inside near the warm station dispatch-room doorway. Exhausted, snow on boots, coats open. Ilya 34, dark short hair; Anna 31, brown bob and olive coat; Viktor 46, moustache and glasses. Recognisable faces. Anna sets her medical bag down, Viktor sits warming his hands, Ilya leans against the doorway. Blue snowy mountains at night through the background window. Plausible early-2000s station materials, human relief rather than triumphant poses. No fourth person, mimic inside, visible wounds or extra characters.

### MimicGoodTea

Use the dispatcher room as exact layout reference and approved GoodArrival as style reference. Intimate tabletop close-up: exactly THREE ordinary steaming ceramic tea mugs newly set close together on the worn reddish wooden desk, folded olive expedition glove beside them, old analog radio behind, warm desk lamp and three unlabelled CRT monitors. Distant blue snowy ridge and red mast beacon through three vertical window panes. Convey the presence of all three returned crew through the cups; no people need appear. Strong contact shadows, no floating objects. Quiet understated warmth, not celebration.

### MimicNeutralRooms

Exterior of a compact snowbound mountain-station verification checkpoint at night. TWO separate enclosed heated concrete-and-metal rooms side by side, thick solid central partition, distinct locked outer doors and small frosted observation windows. Behind each window a separate indistinct winter-coat silhouette, no recognisable face or gender. Both safely warm and alive, separated. Soft amber heater light behind glass; blue-grey snow, wind and a dim floodlight. Station entrance at the side remains closed. Humane secure containment, uncertainty without attack. Real door frames and opaque partition, never a shared open room. No dead body, blood, fire or exposed person freezing outside.

### MimicNeutralWindow

Use NeutralRooms as exact architecture and style reference. Tight cinematic view of its two locked observation windows and thick concrete central partition. Snow and frost on weathered exterior door frames, modest warm light behind both panes. A single ordinary human hand gently presses against one frosted window; a separate indistinct coat silhouette behind the other. No clear identity or gender. Thin cold pre-dawn light on snow and ice. Safe tonight, but a colleague still waits to be admitted; melancholy, unresolved identity, no attack or reveal. Both people remain in separate heated rooms.

### MimicBadEntry

Use dispatcher screenshot for environmental materials. A narrow station service corridor connected to dispatch, worn concrete, steel door just closed, tungsten light deeper inside, cold blue spill from outside. ONE anonymous expedition figure has already crossed the inner threshold and walks away into the station, entirely from behind in a hooded coat. Hide face and body identity so it works for either sex. Wet snow footprints lead inward. Utterly human, calm familiarity makes it unsettling. No additional people, no duplicate victim, no alien, no safe happy team. Low-key lighting, plausible architecture and anatomy.

### MimicBadOutside

Use NeutralRooms for checkpoint architecture and style. Cold floodlit snow outside after the blizzard. Foreground abandoned handheld radio pressed into snow, one expedition glove, deeply scuffed overlapping boot tracks ending nearby. Midground by the shut station door: a low rescue stretcher bearing one entirely covered unidentified person under a plain dark olive blanket. No visible face, body parts, blood or injury. Works for any victim and copied identity. No other visible people or mimic reveal. Two checkpoint doors and masonry behind, no inviting open passage. Sombre human loss, not spectacle. Icy blue shadows, one distant small warm lamp. Radio clear as an object, no written labels.

### MimicBadRadio

Use dispatcher screenshot for environment and GoodTea for painterly style, but create a distinct cold aftermath. Close-up of old analog radio on the worn reddish wooden desk, small amber dial still lit, coiled microphone cable on the surface, a SINGLE untouched ceramic mug, steam gone. Three CRT monitors dark behind, empty dispatcher chair partly visible, snowy mountains through three vertical window panes. Desk lamp OFF, weak blue predawn and dial glow are the light sources. Silence after an irreversible choice. No people, blood or shattered objects; no visual claim about who died or whether the intruder is still in the building. Valid both after entry of a mimic and loss of a person outside.

## Ограничения

Кадры — художественный эпилог, не точный стоп-кадр трёхмерной геометрии КПП. Они показывают последствия и настроение, не новую улику. Финальная камера/монтаж и подписи проверяются в настоящем Play Mode отдельно от качества исходного PNG.
