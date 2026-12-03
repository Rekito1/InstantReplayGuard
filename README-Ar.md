# Instant Replay Guard

أداة صغيرة لويندوز تراقب حالة NVIDIA Instant Replay، وتطلب من NVIDIA App تشغيلها بعد مهلة قصيرة إذا توقفت.

## الوظائف

- تقرأ الحالة من واجهة NVIDIA App المحلية، وتكتشف عنوانها الحالي تلقائيًا.
- تنتظر 15 ثانية بعد ملاحظة الإيقاف، ثم تطلب من NVIDIA App تشغيل Instant Replay.
- تنتظر إذا كان ويندوز مقفلًا، أو وُجدت نافذة معلّمة للاستثناء من الالتقاط، أو بقيت عملية مصدر محمي مسجلة في سجلات NVIDIA، أو كان هناك تسجيل آخر نشط.
- تعيد المحاولة ثلاث مرات كحد أقصى، ثم تنتظر 30 دقيقة.
- لا تحتاج Python أو Codex أو صلاحيات مسؤول أو اختصار لوحة مفاتيح.

لا تتجاوز الأداة DRM أو HDCP أو قيود NVIDIA. إذا لم تتوفر واجهة NVIDIA المحلية، تنتظر دون تغيير حالة الالتقاط.

## المتطلبات والتثبيت

- Windows 10/11، وNVIDIA App مع تفعيل In-Game Overlay.
- يحتاج NVIDIA App إصدار 11.0.9.5xx أو أحدث.
- افتح إعدادات NVIDIA App وفعّل **MCP server access**، وتأكد من تفعيل **In-Game Overlay** من Settings ثم Features.
- حمّل `InstantReplayGuard-Portable.zip` وفك ضغطه في مجلد ثابت لا تنقله لاحقًا.
- شغّل `Install.cmd` بالنقر المزدوج مرة واحدة. يضيف البرنامج نفسه إلى بدء تشغيل ويندوز ويبدأ فورًا؛ لا يحتاج Python أو صلاحيات مسؤول.
- لإيقافه وإزالته من بدء التشغيل، شغّل `Uninstall.cmd`.

السجل المحلي: `%LOCALAPPDATA%\InstantReplayGuard\guard.log`.

## المصدر والبناء

المصدر في `src/InstantReplayGuard.cs`. يمكن بناء الملف باستخدام مترجم C# المرفق مع .NET Framework:

```powershell
csc.exe /nologo /target:winexe /out:dist\InstantReplayGuard.exe /reference:System.dll src\InstantReplayGuard.cs
```

الملف التنفيذي غير موقّع رقميًا؛ راجع المصدر وبصمة SHA-256 قبل تشغيله.

## حدود الأداة

- أداة مجتمعية وليست منتجًا من NVIDIA، ولم تخضع لتدقيق أمني مستقل.
- قد تتغير واجهة NVIDIA المحلية بين الإصدارات.
- يعتمد فحص الحماية على علامات Windows وسجلات NVIDIA؛ لا يمكن ضمان اكتشاف كل طرق المحتوى المحمي، وتظل قرارات NVIDIA هي الحاكمة.

مرخصة تحت MIT. راجع [LICENSE](LICENSE). لا توجد صلة أو اعتماد من NVIDIA Corporation.
