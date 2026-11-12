# Художественные материалы

## Панорама за окном

Файл: `Assets/_Game/Resources/Art/MountainNight.png`.

Создана встроенным инструментом imagegen по запросу команды. Это самостоятельный фон внешнего мира: окно, мебель, приборы, свет и снег остаются объектами Unity. Оригинальный файл сохранён без изменения пропорций. Панорама используется как дальний фон, поэтому не должна подменять ближние интерактивные объекты.

Промпт генерации:

> Use case: stylized-concept. Asset type: finished panoramic background texture for the exterior seen through a mountain radio station's window in a Unity detective game. Generate ONLY the exterior landscape, no window, no frame, no room or desk, no UI, no text. Wide landscape panorama about 2:1, detailed hand-painted realistic game background, restrained cinematic painterly realism matching an atmospheric late twentieth-century research outpost. Cold indigo blue night, layered jagged snow-covered alpine peaks across the left and center distance, fine windblown snow, pale moonlight on craggy ridges. At the right third a small weather-beaten scientific station on a snowy rise, two tiny warm amber windows, slim radio mast with a single dim red warning light. Bottom third an unobtrusive snowy foreground valley, upper third deep navy clouds, not pure black. Readable detailed silhouettes, believable snow texture, gentle atmospheric perspective, calm quiet isolation, no monster, no people, no water or sea. Low contrast enough to remain background behind warm indoor foreground objects. Full bleed, sharp, production quality, no lettering, no logos, no watermark.

## Геометрия и материалы

Модели начальной комнаты, скруглённые корпуса, керамическая чашка и плафон создаются кодом проекта. Материалы дерева, окрашенного металла и бумаги используют собственный процедурный шейдер. Служебные изображения приборов также создаются кодом; они не являются готовым интерфейсом расследования.

## Луна после временной перебивки

`Resources/Art/MountainNightMoonless.png` — вариант исходной панорамы, созданный встроенным imagegen: удалены только луна и ближайшее свечение, участок заполнен облаками. В игре этот вариант подмешивается только в малой области старой луны; горы и станция используют исходные пиксели. `Signal/NightSky` выводит исходный лунный диск отдельным слоем в новом положении. Полная панорама не сдвигается.

Промпт: «Remove ONLY the small bright moon and its immediate glow in the upper left sky (moon center approximately 25% of width and 13% of height). Inpaint that tiny area with seamless matching dark blue textured clouds. Preserve all other composition, mountains, station, snow, antenna, lighting and color. Keep the original 2:1 aspect ratio.»
