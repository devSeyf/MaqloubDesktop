# Maqloub – Privacy Policy

_Last updated: December 2026_

Maqloub is a small Windows app that fixes text typed on the wrong keyboard layout.

## What Maqloub does with your data

- **Selected text and the clipboard.** When you press Maqloub's shortcut, it copies the text you selected, converts it, pastes the result, and then puts your previous clipboard content back. This happens only on your computer, only when you press the shortcut, and the text is never saved or sent anywhere.
- **Settings.** Your choices (keyboard layouts, shortcut, options, excluded apps) are stored in a file on your computer: `%APPDATA%\Maqloub\settings.json`.
- **Word counter.** Maqloub counts how many words you fixed (shown in its About section) in `%APPDATA%\Maqloub\usage.json`. Only numbers are stored, never the words.
- **Log file.** Technical messages (for example "shortcut registered") are written to `%LOCALAPPDATA%\Maqloub\logs` so you can send them if something goes wrong. The log never contains the text you convert.
- **Foreground app name.** To support the "excluded apps" list, Maqloub checks the name of the app in front (for example `game.exe`). This is never stored except in the list you create yourself.

## What Maqloub does not do

- It does not connect to the internet.
- It does not collect analytics, telemetry, crash reports, or any personal information.
- It does not log your keystrokes. It only reacts to its own shortcut.
- It does not share anything with anyone.

## Removing your data

Uninstall Maqloub and delete the folders `%APPDATA%\Maqloub` and `%LOCALAPPDATA%\Maqloub`.

## Contact

Questions? Open an issue at https://github.com/devSeyf/MaqloubDesktop/issues

---

# مقلوب – سياسة الخصوصية

_آخر تحديث: ديسمبر 2026_

مقلوب برنامج صغير لنظام Windows يصحّح النص المكتوب على لغة الكيبورد الغلط.

## ماذا يفعل مقلوب ببياناتك

- **النص المحدد والحافظة:** عند الضغط على اختصار مقلوب، ينسخ النص المحدد ويحوّله ويلصق النتيجة، ثم يعيد محتوى الحافظة السابق. يحدث هذا على جهازك فقط وعند ضغط الاختصار فقط، ولا يُحفظ النص ولا يُرسل إلى أي مكان.
- **الإعدادات:** تُحفظ اختياراتك (لغات الكيبورد، الاختصار، الخيارات، البرامج المستثناة) في ملف على جهازك: `%APPDATA%\Maqloub\settings.json`.
- **عدّاد الكلمات:** يعدّ مقلوب الكلمات التي صححتها (تظهر في قسم "حول مقلوب") في الملف `%APPDATA%\Maqloub\usage.json`. تُحفظ الأرقام فقط، وليس الكلمات.
- **ملف السجل:** تُكتب رسائل تقنية (مثل "تم تسجيل الاختصار") في `%LOCALAPPDATA%\Maqloub\logs` لترسلها إن حدثت مشكلة. لا يحتوي السجل أبداً على النص الذي تحوّله.
- **اسم البرنامج الأمامي:** لدعم قائمة البرامج المستثناة، يتحقق مقلوب من اسم البرنامج المفتوح في الواجهة (مثل `game.exe`)، ولا يُحفظ إلا في القائمة التي تنشئها بنفسك.

## ما لا يفعله مقلوب

- لا يتصل بالإنترنت.
- لا يجمع أي إحصائيات أو بيانات استخدام أو تقارير أعطال أو معلومات شخصية.
- لا يسجّل ما تكتبه، بل يستجيب لاختصاره فقط.
- لا يشارك أي شيء مع أي جهة.

## حذف بياناتك

أزل تثبيت مقلوب واحذف المجلدين `%APPDATA%\Maqloub` و `%LOCALAPPDATA%\Maqloub`.

## التواصل

لأي سؤال: https://github.com/devSeyf/MaqloubDesktop/issues
