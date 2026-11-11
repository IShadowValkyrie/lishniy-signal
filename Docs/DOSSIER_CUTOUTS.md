# Оформление досье и прозрачные портреты

Редактирование: встроенный imagegen, прозрачный PNG с настоящим альфа-каналом. Исходники сохранены отдельно.

Итоговые ассеты:

- [Портреты экспедиции](/home/maksim/Desktop/НТО/LishniySignal/Assets/_Game/Resources/Art/ExpeditionPortraitsCutout.png)
- [Портрет пасхалки](/home/maksim/Desktop/НТО/LishniySignal/Assets/_Game/Resources/Art/SecretPortraitCutout.png)

## Промпт для сотрудников

Use case: background-extraction. Edit target: the supplied three-person portrait atlas. Remove ONLY the gray backdrop behind all three people and make it genuine transparent alpha. Preserve the exact same three faces, expressions, hair, eyeglasses, clothes, skin texture, muted analog color, image framing, each portrait's size and location. Preserve the exact three equal-width square panel layout in a 3:1 landscape canvas; left man, center woman, right man. Each person's bust stays inside its original third; preserve bottom crop at lower chest. Clean natural hair edges, no white halo, no extra shadow or outline, no checkerboard painted into pixels, no text, no frame. Output a transparent PNG atlas.

## Промпт для пасхалки

Use case: background-extraction. Edit the supplied photo: remove only the pale background, producing genuinely transparent PNG alpha around the person. Preserve the person's exact face, glasses, hair, hand under chin, clothes, pose, expression, photographic texture and original square framing. Do not beautify or redraw the face; do not add props. Clean natural hair edges without white halo or outline. No checkerboard painted into pixels, no shadow, no lettering.

## В игре

Шейдер DossierPortrait учитывает прозрачность, слегка приглушает цвета и смягчает нижний край изображения, чтобы портрет выглядел отпечатанным на бумаге. Вёрстка дополнена номерами дел, отдельными заголовками, разделительными линиями и архивной подписью. Перелистывание и содержание досье сохранены.

Итоговая композиция: почти вертикальная камера для чтения, светлая бумага, чёрный машинописный текст, крупное имя, жирные заголовки разделов без фоновых полос и небольшие красные архивные метки в шапке.
