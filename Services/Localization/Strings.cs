namespace Maqloub.Services.Localization;

/// <summary>
/// Every text shown in the app, in English and Arabic side by side.
/// </summary>
public sealed class Strings
{
    private readonly bool _arabic;

    public Strings(bool arabic) => _arabic = arabic;

    public bool IsArabic => _arabic;

    private string T(string english, string arabic) => _arabic ? arabic : english;

    // Header
    public string AppName => T("Maqloub", "مقلوب");
    public string AppSubtitle => T("Fix text typed on the wrong keyboard layout", "صحّح النص المكتوب على لغة الكيبورد الغلط");
    public string StatusRunning => T("Running", "يعمل");
    public string StatusNotRunning => T("Not running", "متوقف");

    // Welcome
    public string WelcomeTitle => T("Welcome to Maqloub", "أهلاً بك في مقلوب");
    public string WelcomeText => T("We picked settings for you. Check them and press Save to start.",
                                   "اخترنا لك إعدادات جاهزة. راجعها واضغط حفظ لتبدأ.");

    // Layouts
    public string LayoutsTitle => T("Keyboard layouts", "لغات الكيبورد");
    public string LayoutsHint => T("Maqloub flips text between these two layouts.", "مقلوب يقلب النص بين هاتين اللغتين.");
    public string ThirdLayoutPlaceholder => T("Third layout (optional)", "لغة ثالثة (اختياري)");
    public string ThirdLayoutHint => T("With three layouts, press the shortcut again to try the next one.",
                                       "مع ثلاث لغات، اضغط الاختصار مرة ثانية لتجربة اللغة التالية.");
    public string CapsFixedToastTitle => T("Caps Lock fixed", "تم تصحيح Caps Lock");
    public string Swap => T("Swap", "تبديل");
    public string OneLayoutWarning => T("Windows has only one keyboard layout. Add a second one to use Maqloub.",
                                        "يوجد في Windows لغة كيبورد واحدة فقط. أضف لغة ثانية لتستخدم مقلوب.");
    public string OpenLanguageSettings => T("Open language settings", "افتح إعدادات اللغة");
    public string Refresh => T("Refresh", "تحديث");

    // Shortcut
    public string ShortcutTitle => T("Shortcut", "الاختصار");
    public string ShortcutHint => T("Click the box, then press the keys you want.", "اضغط على المربع، ثم اضغط الأزرار التي تريدها.");
    public string ShortcutRecording => T("Press your shortcut…", "اضغط الاختصار…");

    // Try it
    public string TryTitle => T("Try it", "جرّبه");
    public string TryHint(string shortcut) => T($"Select the text below and press {shortcut}.", $"حدد النص بالأسفل واضغط {shortcut} لتحويله.");
    public string NoSelectionTip => T("Tip: nothing selected? Maqloub fixes the wrongly typed words at the end of the line.",
                                      "نصيحة: لم تحدد شيئاً؟ مقلوب يصلح الكلمات المكتوبة غلط في آخر السطر.");
    public string TryHintNotRunning => T("Press Save first, then select the text below and press your shortcut.",
                                         "اضغط حفظ أولاً، ثم حدد النص بالأسفل واضغط الاختصار.");

    // Options
    public string OptionsTitle => T("Options", "خيارات");
    public string StartWithWindows => T("Start with Windows", "التشغيل مع Windows");
    public string SwitchLayout => T("Switch keyboard layout after flipping", "تبديل لغة الكيبورد بعد القلب");
    public string SwitchLayoutHint => T("So you can keep typing in the right language.", "لتكمل الكتابة باللغة الصحيحة مباشرة.");
    public string UndoToastOption => T("Show Undo after flipping", "إظهار زر التراجع بعد القلب");
    public string UndoToastOptionHint => T("A small notification you can click to put the text back.",
                                           "إشعار صغير تضغط عليه لإرجاع النص كما كان.");
    public string AppLanguage => T("App language", "لغة البرنامج");
    public string LanguageSystem => T("System default", "حسب النظام");

    // Excluded apps
    public string ExcludedTitle => T("Excluded apps", "برامج مستثناة");
    public string ExcludedHint => T("The shortcut turns off while these apps are in front, so they get the keys instead. Useful for games.",
                                    "يتوقف الاختصار عندما تكون هذه البرامج في المقدمة، فتصلها الأزرار بدلاً منه. مفيد للألعاب.");
    public string ExcludedEmpty => T("No excluded apps.", "لا توجد برامج مستثناة.");
    public string ExcludedPick => T("Choose an open app", "اختر برنامجاً مفتوحاً");
    public string Add => T("Add", "إضافة");
    public string Remove => T("Remove", "إزالة");

    // About
    public string AboutTitle => T("About Maqloub", "حول مقلوب");
    public string AboutText(string version) => T($"Version {version} · Free, offline, no data collected.",
                                                 $"الإصدار {version} · مجاني، بدون إنترنت، ولا يجمع أي بيانات.");
    public string Stats(int total, int month) => total == 0
        ? T("Your fixed words will be counted here.", "سيظهر هنا عدد الكلمات التي صححتها.")
        : T($"You've fixed {total:N0} words ({month:N0} this month).", $"صححت {total:N0} كلمة ({month:N0} هذا الشهر).");
    public string RateInStore => T("Rate in the Store", "قيّم في المتجر");
    public string SendFeedback => T("Send feedback", "أرسل ملاحظة");
    public string PrivacyPolicy => T("Privacy policy", "سياسة الخصوصية");
    public string OpenLog => T("Open log file", "افتح ملف السجل");

    // Footer
    public string Save => T("Save", "حفظ");
    public string Version(string version) => T($"Version {version}", $"الإصدار {version}");

    // Validation and errors
    public string ChooseTwoLayouts => T("Choose two keyboard layouts.", "اختر لغتين للكيبورد.");
    public string LayoutsMustDiffer => T("Choose two different layouts.", "اختر لغتين مختلفتين.");
    public string ChooseShortcut => T("Choose a shortcut.", "اختر اختصاراً.");
    public string ShortcutNeedsModifier => T("A shortcut must include Ctrl, Alt, Shift or Win.", "يجب أن يحتوي الاختصار على Ctrl أو Alt أو Shift أو Win.");
    public string ShortcutKeyUnsupported => T("Use a letter, number, Space, F1–F24 or a navigation key.", "استخدم حرفاً أو رقماً أو Space أو F1–F24 أو زر تنقل.");
    public string ShortcutUnavailable => T("Another app is using this shortcut. Choose another one.", "برنامج آخر يستخدم هذا الاختصار. اختر غيره.");
    public string SaveFailed => T("Settings couldn't be saved.", "تعذّر حفظ الإعدادات.");
    public string Saved => T("Saved.", "تم الحفظ.");
    public string StartupBlockedByUser => T("Startup is turned off in Task Manager › Startup apps. Turn it on there.",
                                            "التشغيل مع Windows معطّل من مدير المهام › تطبيقات بدء التشغيل. فعّله من هناك.");
    public string StartupBlockedByPolicy => T("Your organization doesn't allow Maqloub to start with Windows.",
                                              "مؤسستك لا تسمح بتشغيل مقلوب مع Windows.");
    public string StartupFailed => T("Couldn't set Maqloub to start with Windows.", "تعذّر ضبط مقلوب ليعمل مع Windows.");

    // Toasts
    public string RunningToastTitle => T("Maqloub is running", "مقلوب يعمل");
    public string RunningToastText(string shortcut) => T($"Select text and press {shortcut}. Maqloub is in the tray, next to the clock.",
                                                          $"حدد نصاً واضغط {shortcut} لتحويله. ستجد مقلوب بجانب الساعة.");
    public string AdminToastTitle => T("Can't flip text here", "لا يمكن القلب هنا");
    public string AdminToastText => T("This app runs as administrator, so Windows doesn't let Maqloub change its text.",
                                      "هذا البرنامج يعمل كمسؤول، لذلك لا يسمح Windows لمقلوب بتعديل النص فيه.");
    public string LegacyInstallToastTitle => T("Old Maqloub version found", "وُجدت نسخة قديمة من مقلوب");
    public string LegacyInstallToastText => T("An older Maqloub is still installed. Uninstall it from Settings > Apps so it doesn't start instead of this one.",
                                              "ما زالت نسخة قديمة من مقلوب مثبتة. أزلها من الإعدادات > التطبيقات حتى لا تعمل بدلاً من هذه النسخة.");
    public string FlippedToastTitle(string layoutName) => T($"Flipped to {layoutName}", $"تم القلب إلى {layoutName}");
    public string FlippedToastText => T("Not what you meant?", "ليس ما تقصده؟");
    public string Undo => T("Undo", "تراجع");
    public string RatingToastTitle => T("Enjoying Maqloub?", "هل أعجبك مقلوب؟");
    public string RatingToastText => T("A quick rating in the Store helps a lot.", "تقييم سريع في المتجر يساعدنا كثيراً.");
    public string Rate => T("Rate", "قيّم");
    public string ShortcutLostToastTitle => T("Shortcut unavailable", "الاختصار غير متاح");
    public string ShortcutLostToastText => T("Another app took Maqloub's shortcut. Open Maqloub to choose a new one.",
                                             "برنامج آخر أخذ اختصار مقلوب. افتح مقلوب لتختار اختصاراً جديداً.");

    // Tray menu
    public string TrayPause => T("Pause Maqloub", "إيقاف مقلوب مؤقتاً");
    public string TrayResume => T("Resume Maqloub", "تشغيل مقلوب");
    public string StatusPaused => T("Paused", "موقوف مؤقتاً");
    public string TraySettings => T("Settings", "الإعدادات");
    public string TrayReset => T("Reset settings", "إعادة ضبط الإعدادات");
    public string TrayExit => T("Exit Maqloub", "إغلاق مقلوب");
}
