# Native review checklist: the 40 most important texts per language

This page is for a volunteer who reads one language. The texts are machine translations that an independent back-translation audit checked (see the Language row in [avalonia-parity.md](avalonia-parity.md)). Read the 40 texts of your language, the 5 density texts, the 14 icon size and link texts and the 42 startup manager and switch texts at the end of this page, compare each with the English text, and send a correction as a pull request or an issue (see `source/BCU.Avalonia/README.md`, "Languages").

These lists are not complete. The texts of the startup manager are in the last section of this page (audit 2). The command dialogs (Properties, Modify, MsiExec, Help, About, the lookup of applications), the advanced filter and the columns dialog are not in them. The files `source/BCU.Avalonia/Properties/Strings.<language>.resx` hold every text.

What to check first: a text that says Delete where English says Uninstall (or the other way round), a missing "not", a Cancel that reads as Close, a Protected that reads as Skipped, and a count `{0}` that reads as a name. Keep `{0}`, `{1}`, access keys, the product names and the key names. Keep a label short: the buttons and badges have a fixed width.

Glossary: Uninstall = run the uninstaller of a program. Remove = take an entry out of a list or the registry. Delete = delete files. Leftovers = files and registry entries that remain after an uninstall. Protected = never removed, by design. Skipped = not processed in this run.

Keys: Command_Uninstall, Command_UninstallQuietly, Details_UninstallSelected, Command_UninstallTooltip, Flow_ConfirmTitle, Confirm_Intro, Confirm_QuietHint, Confirm_Summary, Confirm_Start, Confirm_NothingToRun, Plan_WillRun, Reason_Protected, Outcome_Skipped, Outcome_Protected, Outcome_Failed, Run_Cancel, Run_CancelRequested, Flow_Cancel, Flow_Close, Leftovers_Intro, Leftovers_SelectGood, Leftovers_SelectNone, Leftovers_Delete, Leftovers_KeepAll, Leftovers_ProtectedReason, Leftovers_ConfirmLow, Leftovers_TooUncertain, Confirm_StartSimulation, Confirm_SimulateHint, Confirm_SimulationOnly, Leftovers_PreviewOnly, RestorePoint_Description, Stop_Confirm, Stop_Yes, Stop_No, Confirm_ProcessHint, Restart_Question, Chip_Verified, Chip_Unverified, Certificate_NoCertificate

## ar

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | إلغاء التثبيت |
| `Command_UninstallQuietly` | Uninstall quietly | إلغاء تثبيت صامت |
| `Details_UninstallSelected` | Uninstall selected | إلغاء تثبيت المحدد |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | يلغي تثبيت التطبيقات المحددة. تظهر رسالة تأكيد أولًا. |
| `Flow_ConfirmTitle` | Uninstall applications | إلغاء تثبيت التطبيقات |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | راجع القائمة قبل المتابعة. لا يُلغى تثبيت إلا التطبيق الذي حالته «سيتم التشغيل». لا يُشغَّل التطبيق المتجاوَز أبدًا. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | لا يعرض برنامج إلغاء التثبيت الصامت أي نوافذ. التطبيق الذي لا يملكه يشغّل برنامج إلغاء التثبيت الخاص به مع نوافذه. |
| `Confirm_Summary` | {0} will run, {1} skipped | سيتم تشغيل {0}، وتجاوز {1} |
| `Confirm_Start` | Uninstall ({0}) | إلغاء تثبيت ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | لا يمكن إلغاء تثبيت أي تطبيق محدد. |
| `Plan_WillRun` | Will run | سيتم التشغيل |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | التطبيق مكوّن نظام، أو يحتاجه Windows أو تطبيق آخر، أو يضع عليه المثبّت علامة محمي. |
| `Outcome_Skipped` | Skipped | تم التجاوز |
| `Outcome_Protected` | Protected | محمي |
| `Outcome_Failed` | Failed | فشل |
| `Run_Cancel` | Cancel uninstall | إلغاء عملية إلغاء التثبيت |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | تم طلب الإلغاء. تُتجاوَز التطبيقات المنتظرة. لا يُوقَف برنامج إلغاء تثبيت قيد العمل: تنتهي العملية عندما ينتهي هو أو عندما تنتهي مهلة الانتظار. |
| `Flow_Cancel` | Cancel | إلغاء |
| `Flow_Close` | Close | إغلاق |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | بقيت هذه العناصر بعد إلغاء التثبيت. افحص كل عنصر قبل حذفه. العناصر ذات درجة الثقة «جيد» و«جيد جدًا» محددة. لا يُحذف العنصر المحمي أبدًا. |
| `Leftovers_SelectGood` | Select Good and Very good | تحديد «جيد» و«جيد جدًا» |
| `Leftovers_SelectNone` | Select none | إلغاء التحديد |
| `Leftovers_Delete` | Delete {0} selected | حذف المحدد ({0}) |
| `Leftovers_KeepAll` | Keep all and close | إبقاء الكل وإغلاق |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | محمي، لا يُحذف أبدًا: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | فحصت العناصر المحددة ذات درجة الثقة الأقل من «جيد» (العدد: {0}). احذفها أيضًا. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | درجة الثقة منخفضة جدًا، لا يُحذف أبدًا |
| `Confirm_StartSimulation` | Simulate ({0}) | محاكاة ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | تُمثَّل العملية فقط. لا يبدأ أي برنامج إلغاء تثبيت ولا أي أمر، ولا تُنشأ نقطة استعادة، ولا يُحذف شيء. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | يمكن الآن تشغيل محاكاة فقط. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | يأتي الفحص بعد محاكاة. التطبيقات ما زالت مثبّتة، لذلك لا يُحذف شيء. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: قبل إلغاء تثبيت التطبيقات ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | هل تريد إيقاف البرامج المدرجة (العدد: {0})؟ يضيع العمل غير المحفوظ فيها. |
| `Stop_Yes` | Stop the programs | إيقاف البرامج |
| `Stop_No` | Do not stop | عدم الإيقاف |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | أغلق هذه البرامج وابدأ من جديد، أو أكّد المتابعة. لا توقف المحاكاة أي برنامج. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | هل تريد إغلاق البرنامج وتشغيله من جديد بصلاحيات المسؤول؟ لا تُحفظ علامات التحديد في القائمة. قد يطلب Windows إذنك للبدء. |
| `Chip_Verified` | Verified | موثّق |
| `Chip_Unverified` | Unverified | غير موثّق |
| `Certificate_NoCertificate` | No certificate | لا توجد شهادة |

## cs

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Odinstalovat |
| `Command_UninstallQuietly` | Uninstall quietly | Odinstalovat tiše |
| `Details_UninstallSelected` | Uninstall selected | Odinstalovat vybrané |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Odinstaluje vybrané aplikace. Nejdříve se zobrazí potvrzení. |
| `Flow_ConfirmTitle` | Uninstall applications | Odinstalovat aplikace |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Před pokračováním zkontrolujte seznam. Odinstaluje se jen aplikace se stavem „Spustí se“. Přeskočená aplikace se nikdy nespustí. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Tichý odinstalátor nezobrazuje žádná dialogová okna. Aplikace bez něj spustí vlastní odinstalátor s jeho dialogovými okny. |
| `Confirm_Summary` | {0} will run, {1} skipped | Spustí se: {0}, přeskočí se: {1} |
| `Confirm_Start` | Uninstall ({0}) | Odinstalovat: {0} |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Žádnou vybranou aplikaci nelze odinstalovat. |
| `Plan_WillRun` | Will run | Spustí se |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Aplikace je systémová součást, nebo ji potřebuje Windows či jiná aplikace, nebo ji její instalátor označuje jako chráněnou. |
| `Outcome_Skipped` | Skipped | Přeskočeno |
| `Outcome_Protected` | Protected | Chráněno |
| `Outcome_Failed` | Failed | Selhalo |
| `Run_Cancel` | Cancel uninstall | Zrušit odinstalaci |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Bylo požádáno o zrušení. Čekající aplikace se přeskočí. Běžící odinstalátor se nezastaví: běh skončí, když odinstalátor skončí nebo když vyprší doba čekání. |
| `Flow_Cancel` | Cancel | Zrušit |
| `Flow_Close` | Close | Zavřít |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Tyto položky zůstaly po odinstalaci. Každou položku zkontrolujte, než ji smažete. Položky se spolehlivostí „Dobrá“ a „Velmi dobrá“ jsou vybrané. Chráněná položka se nikdy nesmaže. |
| `Leftovers_SelectGood` | Select Good and Very good | Vybrat „Dobrá“ a „Velmi dobrá“ |
| `Leftovers_SelectNone` | Select none | Zrušit výběr |
| `Leftovers_Delete` | Delete {0} selected | Smazat vybrané: {0} |
| `Leftovers_KeepAll` | Keep all and close | Ponechat vše a zavřít |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Chráněno, nikdy se nesmaže: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Zkontroloval jsem vybrané položky se spolehlivostí pod „Dobrá“ (počet: {0}). Smažte je také. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Spolehlivost je příliš nízká, nikdy se nesmaže |
| `Confirm_StartSimulation` | Simulate ({0}) | Simulovat: {0} |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Běh se jen předvede. Nespustí se žádný odinstalátor ani příkaz, nevytvoří se bod obnovení a nic se nesmaže. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Nyní lze spustit jen simulaci. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Hledání následuje po simulaci. Aplikace jsou stále nainstalované, proto se nic nesmaže. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: před odinstalací aplikací ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Zastavit uvedené programy (počet: {0})? Neuložená práce v nich se ztratí. |
| `Stop_Yes` | Stop the programs | Zastavit programy |
| `Stop_No` | Do not stop | Nezastavovat |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Zavřete tyto programy a začněte znovu, nebo potvrďte, že chcete pokračovat. Simulace nezastaví žádný program. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Zavřít program a znovu ho spustit s právy správce? Zaškrtnutí v seznamu se neuchovají. Windows se vás může zeptat na povolení spuštění. |
| `Chip_Verified` | Verified | Ověřeno |
| `Chip_Unverified` | Unverified | Neověřeno |
| `Certificate_NoCertificate` | No certificate | Žádný certifikát |

## de

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Deinstallieren |
| `Command_UninstallQuietly` | Uninstall quietly | Still deinstallieren |
| `Details_UninstallSelected` | Uninstall selected | Auswahl deinstallieren |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Deinstalliert die ausgewählten Anwendungen. Zuerst erscheint eine Bestätigung. |
| `Flow_ConfirmTitle` | Uninstall applications | Anwendungen deinstallieren |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Prüfen Sie die Liste, bevor Sie fortfahren. Nur eine Anwendung mit dem Status „Wird ausgeführt“ wird deinstalliert. Eine übersprungene Anwendung wird nie ausgeführt. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Ein stiller Uninstaller zeigt keine Dialoge. Eine Anwendung ohne ihn startet ihren eigenen Uninstaller mit Dialogen. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} werden ausgeführt, {1} übersprungen |
| `Confirm_Start` | Uninstall ({0}) | Deinstallieren ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Keine ausgewählte Anwendung kann deinstalliert werden. |
| `Plan_WillRun` | Will run | Wird ausgeführt |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Die Anwendung ist eine Systemkomponente, oder Windows oder eine andere Anwendung braucht sie, oder ihr Installer markiert sie als geschützt. |
| `Outcome_Skipped` | Skipped | Übersprungen |
| `Outcome_Protected` | Protected | Geschützt |
| `Outcome_Failed` | Failed | Fehlgeschlagen |
| `Run_Cancel` | Cancel uninstall | Deinstallation abbrechen |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Ein Abbruch wurde angefordert. Die wartenden Anwendungen werden übersprungen. Ein laufender Uninstaller wird nicht beendet: Der Lauf endet, wenn er fertig ist oder wenn die Wartezeit abläuft. |
| `Flow_Cancel` | Cancel | Abbrechen |
| `Flow_Close` | Close | Schließen |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Diese Elemente sind nach der Deinstallation geblieben. Prüfen Sie jedes Element, bevor Sie es löschen. Die Elemente mit der Zuverlässigkeit „Gut“ und „Sehr gut“ sind ausgewählt. Ein geschütztes Element wird nie gelöscht. |
| `Leftovers_SelectGood` | Select Good and Very good | „Gut“ und „Sehr gut“ wählen |
| `Leftovers_SelectNone` | Select none | Keine auswählen |
| `Leftovers_Delete` | Delete {0} selected | {0} ausgewählte löschen |
| `Leftovers_KeepAll` | Keep all and close | Alle behalten und schließen |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Geschützt, wird nie gelöscht: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Ich habe die ausgewählten Elemente mit einer Zuverlässigkeit unter „Gut“ geprüft (Anzahl: {0}). Löschen Sie diese auch. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Zuverlässigkeit zu niedrig, wird nie gelöscht |
| `Confirm_StartSimulation` | Simulate ({0}) | Simulieren ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Der Lauf wird nur durchgespielt. Kein Uninstaller und kein Befehl startet, es entsteht kein Wiederherstellungspunkt und nichts wird gelöscht. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Jetzt ist nur eine Simulation möglich. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Die Suche folgt auf eine Simulation. Die Anwendungen sind noch installiert, darum wird nichts gelöscht. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: vor der Deinstallation der Anwendungen ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Die aufgelisteten Programme beenden ({0})? Nicht gespeicherte Arbeit darin geht verloren. |
| `Stop_Yes` | Stop the programs | Programme beenden |
| `Stop_No` | Do not stop | Nicht beenden |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Schließen Sie diese Programme und starten Sie den Vorgang erneut, oder bestätigen Sie, dass Sie fortfahren. Eine Simulation beendet kein Programm. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Das Programm schließen und mit Administratorrechten neu starten? Die Häkchen der Liste bleiben nicht erhalten. Windows kann Sie um Erlaubnis für den Start bitten. |
| `Chip_Verified` | Verified | Geprüft |
| `Chip_Unverified` | Unverified | Ungeprüft |
| `Certificate_NoCertificate` | No certificate | Kein Zertifikat |

## el

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Απεγκατάσταση |
| `Command_UninstallQuietly` | Uninstall quietly | Σιωπηρή απεγκατάσταση |
| `Details_UninstallSelected` | Uninstall selected | Απεγκατάσταση επιλεγμένων |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Απεγκαθιστά τις επιλεγμένες εφαρμογές. Πρώτα εμφανίζεται επιβεβαίωση. |
| `Flow_ConfirmTitle` | Uninstall applications | Απεγκατάσταση εφαρμογών |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Ελέγξτε τη λίστα πριν συνεχίσετε. Απεγκαθίσταται μόνο μια εφαρμογή με κατάσταση «Θα εκτελεστεί». Μια εφαρμογή που παραλείπεται δεν εκτελείται ποτέ. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Ένας σιωπηρός απεγκαταστάτης δεν εμφανίζει παράθυρα. Μια εφαρμογή χωρίς σιωπηρό απεγκαταστάτη εκτελεί τον δικό της απεγκαταστάτη με τα παράθυρά του. |
| `Confirm_Summary` | {0} will run, {1} skipped | Θα εκτελεστούν: {0}, θα παραλειφθούν: {1} |
| `Confirm_Start` | Uninstall ({0}) | Απεγκατάσταση ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Καμία επιλεγμένη εφαρμογή δεν μπορεί να απεγκατασταθεί. |
| `Plan_WillRun` | Will run | Θα εκτελεστεί |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Η εφαρμογή είναι στοιχείο συστήματος, ή τη χρειάζονται τα Windows ή άλλη εφαρμογή, ή το πρόγραμμα εγκατάστασής της την επισημαίνει ως προστατευμένη. |
| `Outcome_Skipped` | Skipped | Παραλείφθηκε |
| `Outcome_Protected` | Protected | Προστατευμένο |
| `Outcome_Failed` | Failed | Απέτυχε |
| `Run_Cancel` | Cancel uninstall | Ακύρωση απεγκατάστασης |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Ζητήθηκε ακύρωση. Οι εφαρμογές που περιμένουν παραλείπονται. Ένας απεγκαταστάτης που εκτελείται δεν σταματά: η εκτέλεση τελειώνει όταν τελειώσει ο απεγκαταστάτης ή όταν λήξει ο χρόνος αναμονής. |
| `Flow_Cancel` | Cancel | Άκυρο |
| `Flow_Close` | Close | Κλείσιμο |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Αυτά τα στοιχεία έμειναν μετά την απεγκατάσταση. Ελέγξτε κάθε στοιχείο πριν το διαγράψετε. Τα στοιχεία με αξιοπιστία «Καλή» και «Πολύ καλή» είναι επιλεγμένα. Ένα προστατευμένο στοιχείο δεν διαγράφεται ποτέ. |
| `Leftovers_SelectGood` | Select Good and Very good | Επιλογή «Καλή» και «Πολύ καλή» |
| `Leftovers_SelectNone` | Select none | Καμία επιλογή |
| `Leftovers_Delete` | Delete {0} selected | Διαγραφή {0} επιλεγμένων |
| `Leftovers_KeepAll` | Keep all and close | Διατήρηση όλων και κλείσιμο |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Προστατευμένο, δεν διαγράφεται ποτέ: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Εξέτασα τα επιλεγμένα στοιχεία με αξιοπιστία χαμηλότερη από «Καλή» (πλήθος: {0}). Διαγράψτε και αυτά. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Πολύ χαμηλή αξιοπιστία, δεν διαγράφεται ποτέ |
| `Confirm_StartSimulation` | Simulate ({0}) | Προσομοίωση ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Η εκτέλεση απλώς παριστάνεται. Δεν ξεκινά κανένας απεγκαταστάτης ούτε εντολή, δεν δημιουργείται σημείο επαναφοράς και δεν διαγράφεται τίποτα. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Τώρα μπορεί να εκτελεστεί μόνο προσομοίωση. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Η αναζήτηση ακολουθεί μια προσομοίωση. Οι εφαρμογές είναι ακόμα εγκατεστημένες, γι' αυτό δεν διαγράφεται τίποτα. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: πριν από την απεγκατάσταση των εφαρμογών ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Διακοπή των προγραμμάτων της λίστας ({0}); Η εργασία σε αυτά που δεν έχει αποθηκευτεί χάνεται. |
| `Stop_Yes` | Stop the programs | Διακοπή προγραμμάτων |
| `Stop_No` | Do not stop | Χωρίς διακοπή |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Κλείστε αυτά τα προγράμματα και ξεκινήστε ξανά, ή επιβεβαιώστε ότι συνεχίζετε. Η προσομοίωση δεν σταματά κανένα πρόγραμμα. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Να κλείσει το πρόγραμμα και να ξεκινήσει ξανά με δικαιώματα διαχειριστή; Τα σημάδια επιλογής της λίστας δεν διατηρούνται. Τα Windows μπορεί να ζητήσουν την άδειά σας για την εκκίνηση. |
| `Chip_Verified` | Verified | Επαληθευμένο |
| `Chip_Unverified` | Unverified | Μη επαληθευμένο |
| `Certificate_NoCertificate` | No certificate | Χωρίς πιστ/κό |

## es

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Desinstalar |
| `Command_UninstallQuietly` | Uninstall quietly | Desinst. silenciosa |
| `Details_UninstallSelected` | Uninstall selected | Desinstalar selección |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Desinstala las aplicaciones seleccionadas. Antes se muestra una confirmación. |
| `Flow_ConfirmTitle` | Uninstall applications | Desinstalar aplicaciones |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Revise la lista antes de continuar. Solo se desinstala una aplicación con el estado «Se ejecutará». Una aplicación omitida nunca se ejecuta. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Un desinstalador silencioso no muestra diálogos. Una aplicación sin él ejecuta su propio desinstalador con sus diálogos. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} se ejecutarán, {1} omitidas |
| `Confirm_Start` | Uninstall ({0}) | Desinstalar ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Ninguna aplicación seleccionada se puede desinstalar. |
| `Plan_WillRun` | Will run | Se ejecutará |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | La aplicación es un componente del sistema, o Windows u otra aplicación la necesita, o su instalador la marca como protegida. |
| `Outcome_Skipped` | Skipped | Omitida |
| `Outcome_Protected` | Protected | Protegida |
| `Outcome_Failed` | Failed | Fallida |
| `Run_Cancel` | Cancel uninstall | Cancelar desinstalación |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Se pidió cancelar. Las aplicaciones en espera se omiten. Un desinstalador en ejecución no se detiene: la ejecución termina cuando él termina o cuando acaba el tiempo de espera. |
| `Flow_Cancel` | Cancel | Cancelar |
| `Flow_Close` | Close | Cerrar |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Estos elementos quedaron tras la desinstalación. Revise cada elemento antes de borrarlo. Los elementos con confianza Buena y Muy buena están seleccionados. Un elemento protegido nunca se borra. |
| `Leftovers_SelectGood` | Select Good and Very good | Seleccionar Buena y Muy buena |
| `Leftovers_SelectNone` | Select none | No seleccionar |
| `Leftovers_Delete` | Delete {0} selected | Borrar {0} seleccionados |
| `Leftovers_KeepAll` | Keep all and close | Conservar todo y cerrar |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Protegido, nunca se borra: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | He examinado los elementos seleccionados con una confianza inferior a Buena (cantidad: {0}). Bórrelos también. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Confianza demasiado baja, nunca se borra |
| `Confirm_StartSimulation` | Simulate ({0}) | Simular ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | La ejecución solo se representa. No se inicia ningún desinstalador ni comando, no se crea un punto de restauración y no se borra nada. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Ahora solo se puede ejecutar una simulación. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | La búsqueda sigue a una simulación. Las aplicaciones siguen instaladas, por lo que no se borra nada. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: antes de la desinstalación de las aplicaciones ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | ¿Detener los programas de la lista ({0})? Se pierde el trabajo que no esté guardado. |
| `Stop_Yes` | Stop the programs | Detener los programas |
| `Stop_No` | Do not stop | No detener |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Cierre estos programas e inicie de nuevo, o confirme que desea continuar. Una simulación no detiene ningún programa. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | ¿Cerrar el programa e iniciarlo de nuevo con derechos de administrador? Las marcas de la lista no se conservan. Windows puede pedirle que permita el inicio. |
| `Chip_Verified` | Verified | Verificado |
| `Chip_Unverified` | Unverified | Sin verificar |
| `Certificate_NoCertificate` | No certificate | Sin certificado |

## fr

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Désinstaller |
| `Command_UninstallQuietly` | Uninstall quietly | Désinst. silencieuse |
| `Details_UninstallSelected` | Uninstall selected | Désinstaller la sélection |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Désinstalle les applications sélectionnées. Une confirmation s'affiche d'abord. |
| `Flow_ConfirmTitle` | Uninstall applications | Désinstaller des applications |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Vérifiez la liste avant de continuer. Seule une application à l'état « Sera exécuté » est désinstallée. Une application ignorée n'est jamais exécutée. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Un désinstalleur silencieux n'affiche aucune boîte de dialogue. Une application sans désinstalleur silencieux exécute son propre désinstalleur avec ses boîtes de dialogue. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} seront exécutées, {1} ignorées |
| `Confirm_Start` | Uninstall ({0}) | Désinstaller ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Aucune application sélectionnée ne peut être désinstallée. |
| `Plan_WillRun` | Will run | Sera exécuté |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | L'application est un composant système, ou Windows ou une autre application en a besoin, ou son installeur la marque comme protégée. |
| `Outcome_Skipped` | Skipped | Ignorée |
| `Outcome_Protected` | Protected | Protégée |
| `Outcome_Failed` | Failed | Échouée |
| `Run_Cancel` | Cancel uninstall | Annuler la désinstallation |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Une annulation a été demandée. Les applications en attente sont ignorées. Un désinstalleur en cours n'est pas arrêté : l'exécution se termine quand il se termine ou quand le délai d'attente expire. |
| `Flow_Cancel` | Cancel | Annuler |
| `Flow_Close` | Close | Fermer |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Ces éléments sont restés après la désinstallation. Vérifiez chaque élément avant de le supprimer. Les éléments avec la confiance Bon et Très bon sont sélectionnés. Un élément protégé n'est jamais supprimé. |
| `Leftovers_SelectGood` | Select Good and Very good | Sélectionner Bon et Très bon |
| `Leftovers_SelectNone` | Select none | Désélectionner |
| `Leftovers_Delete` | Delete {0} selected | Supprimer {0} sélectionnés |
| `Leftovers_KeepAll` | Keep all and close | Tout conserver et fermer |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Protégé, jamais supprimé : {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | J'ai examiné les éléments sélectionnés avec une confiance inférieure à Bon (nombre : {0}). Supprimez-les aussi. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Confiance trop faible, jamais supprimé |
| `Confirm_StartSimulation` | Simulate ({0}) | Simuler ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | L'exécution est seulement jouée. Aucun désinstalleur et aucune commande ne démarre, aucun point de restauration n'est créé et rien n'est supprimé. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Seule une simulation peut s'exécuter maintenant. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | La recherche suit une simulation. Les applications sont toujours installées, donc rien n'est supprimé. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller : avant la désinstallation des applications ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Arrêter les programmes listés ({0}) ? Le travail non enregistré qu'ils contiennent est perdu. |
| `Stop_Yes` | Stop the programs | Arrêter les programmes |
| `Stop_No` | Do not stop | Ne pas arrêter |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Fermez ces programmes et recommencez, ou confirmez que vous continuez. Une simulation n'arrête aucun programme. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Fermer le programme et le redémarrer avec les droits d'administrateur ? Les coches de la liste ne sont pas conservées. Windows peut vous demander d'autoriser le démarrage. |
| `Chip_Verified` | Verified | Vérifié |
| `Chip_Unverified` | Unverified | Non vérifié |
| `Certificate_NoCertificate` | No certificate | Aucun certificat |

## hu

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Eltávolítás |
| `Command_UninstallQuietly` | Uninstall quietly | Csendes eltávolítás |
| `Details_UninstallSelected` | Uninstall selected | Kijelöltek eltávolítása |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Eltávolítja a kijelölt alkalmazásokat. Előbb megerősítés jelenik meg. |
| `Flow_ConfirmTitle` | Uninstall applications | Alkalmazások eltávolítása |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Folytatás előtt ellenőrizze a listát. Csak a „Futni fog” állapotú alkalmazás lesz eltávolítva. A kihagyott alkalmazás soha nem fut. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | A csendes eltávolító nem mutat párbeszédablakot. A csendes eltávolító nélküli alkalmazás a saját eltávolítóját futtatja, a saját ablakaival. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} fut, {1} kimarad |
| `Confirm_Start` | Uninstall ({0}) | Eltávolítás ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Egyik kijelölt alkalmazás sem távolítható el. |
| `Plan_WillRun` | Will run | Futni fog |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Az alkalmazás rendszerösszetevő, vagy a Windows vagy másik alkalmazás igényli, vagy a telepítője védettnek jelöli. |
| `Outcome_Skipped` | Skipped | Kihagyva |
| `Outcome_Protected` | Protected | Védett |
| `Outcome_Failed` | Failed | Sikertelen |
| `Run_Cancel` | Cancel uninstall | Eltávolítás megszakítása |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Megszakítást kért. A várakozó alkalmazások kimaradnak. A futó eltávolító nem áll le: a futás akkor ér véget, amikor az eltávolító befejeződik, vagy amikor a várakozási idő lejár. |
| `Flow_Cancel` | Cancel | Mégse |
| `Flow_Close` | Close | Bezárás |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Ezek az elemek az eltávolítás után megmaradtak. Törlés előtt ellenőrizze az elemeket. A Jó és a Nagyon jó megbízhatóságú elemek ki vannak jelölve. A védett elem soha nem törlődik. |
| `Leftovers_SelectGood` | Select Good and Very good | Jó és Nagyon jó kijelölése |
| `Leftovers_SelectNone` | Select none | Kijelölés megszüntetése |
| `Leftovers_Delete` | Delete {0} selected | {0} kijelölt törlése |
| `Leftovers_KeepAll` | Keep all and close | Mind marad, bezárás |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Védett, soha nem törlődik: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Megvizsgáltam a {0} kijelölt elemet, amelynek megbízhatósága Jó alatti. Ezeket is törölje. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Túl alacsony megbízhatóság, soha nem törlődik |
| `Confirm_StartSimulation` | Simulate ({0}) | Szimuláció ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Csak eljátssza a futást. Nem indul eltávolító vagy parancs, nem készül visszaállítási pont, és semmi nem törlődik. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Most csak szimuláció futhat. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | A keresés szimuláció után fut. Az alkalmazások még telepítve vannak, ezért semmi nem törlődik. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: {0} alkalmazás eltávolítása előtt |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Leállítja a felsorolt {0} programot? A bennük lévő nem mentett munka elvész. |
| `Stop_Yes` | Stop the programs | Programok leállítása |
| `Stop_No` | Do not stop | Nem állítom le |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Zárja be ezeket a programokat, és kezdje újra, vagy erősítse meg a folytatást. A szimuláció nem állít le programot. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Bezárja a programot, és újraindítja rendszergazdai joggal? A lista jelölései nem maradnak meg. A Windows engedélyt kérhet az indításhoz. |
| `Chip_Verified` | Verified | Ellenőrzött |
| `Chip_Unverified` | Unverified | Ellenőrizetlen |
| `Certificate_NoCertificate` | No certificate | Nincs tanúsítv. |

## id

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Hapus instalasi |
| `Command_UninstallQuietly` | Uninstall quietly | Hapus instalasi senyap |
| `Details_UninstallSelected` | Uninstall selected | Hapus instalasi yang dipilih |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Hapus instalasi aplikasi yang dipilih. Konfirmasi ditampilkan lebih dahulu. |
| `Flow_ConfirmTitle` | Uninstall applications | Hapus instalasi aplikasi |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Periksa daftar sebelum Anda melanjutkan. Hanya aplikasi dengan status “Akan dijalankan” yang dihapus instalasinya. Aplikasi yang dilewati tidak pernah dijalankan. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Uninstaller senyap tidak menampilkan dialog. Aplikasi tanpa uninstaller senyap menjalankan uninstaller sendiri beserta dialognya. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} akan dijalankan, {1} dilewati |
| `Confirm_Start` | Uninstall ({0}) | Hapus instalasi ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Tidak ada aplikasi yang dipilih yang dapat dihapus instalasinya. |
| `Plan_WillRun` | Will run | Akan dijalankan |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Aplikasi ini adalah komponen sistem, atau Windows atau aplikasi lain memerlukannya, atau installer-nya menandainya sebagai terlindungi. |
| `Outcome_Skipped` | Skipped | Dilewati |
| `Outcome_Protected` | Protected | Terlindungi |
| `Outcome_Failed` | Failed | Gagal |
| `Run_Cancel` | Cancel uninstall | Batalkan hapus instalasi |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Pembatalan diminta. Aplikasi yang menunggu dilewati. Uninstaller yang sedang berjalan tidak dihentikan: proses berakhir saat uninstaller selesai atau saat waktu tunggu habis. |
| `Flow_Cancel` | Cancel | Batal |
| `Flow_Close` | Close | Tutup |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Item ini tertinggal setelah hapus instalasi. Periksa setiap item sebelum Anda menghapusnya. Item dengan tingkat keyakinan Baik dan Sangat baik sudah dipilih. Item terlindungi tidak pernah dihapus. |
| `Leftovers_SelectGood` | Select Good and Very good | Pilih Baik dan Sangat baik |
| `Leftovers_SelectNone` | Select none | Batal pilih |
| `Leftovers_Delete` | Delete {0} selected | Hapus {0} yang dipilih |
| `Leftovers_KeepAll` | Keep all and close | Pertahankan semua dan tutup |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Terlindungi, tidak pernah dihapus: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Saya sudah memeriksa {0} item yang dipilih dengan tingkat keyakinan di bawah Baik. Hapus juga item itu. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Keyakinan terlalu rendah, tidak pernah dihapus |
| `Confirm_StartSimulation` | Simulate ({0}) | Simulasikan ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Proses hanya diperagakan. Tidak ada uninstaller atau perintah yang dimulai, tidak ada titik pemulihan yang dibuat, dan tidak ada yang dihapus. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Saat ini hanya simulasi yang dapat berjalan. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Pemindaian ini mengikuti simulasi. Aplikasi masih terinstal, jadi tidak ada yang dihapus. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: sebelum hapus instalasi {0} aplikasi |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Hentikan {0} program yang terdaftar? Pekerjaan di dalamnya yang belum disimpan akan hilang. |
| `Stop_Yes` | Stop the programs | Hentikan program |
| `Stop_No` | Do not stop | Jangan hentikan |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Tutup program ini lalu mulai lagi, atau konfirmasikan bahwa Anda melanjutkan. Simulasi tidak menghentikan program apa pun. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Tutup program dan mulai lagi dengan hak administrator? Tanda centang di daftar tidak disimpan. Windows dapat meminta Anda mengizinkan program dimulai. |
| `Chip_Verified` | Verified | Terverifikasi |
| `Chip_Unverified` | Unverified | Tidak terverifikasi |
| `Certificate_NoCertificate` | No certificate | Tanpa sertifikat |

## it

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Disinstalla |
| `Command_UninstallQuietly` | Uninstall quietly | Disinstalla in silenzio |
| `Details_UninstallSelected` | Uninstall selected | Disinstalla selezionati |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Disinstalla le applicazioni selezionate. Prima appare una conferma. |
| `Flow_ConfirmTitle` | Uninstall applications | Disinstalla applicazioni |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Controllare l'elenco prima di continuare. Solo un'applicazione con lo stato "Verrà eseguita" viene disinstallata. Un'applicazione ignorata non viene mai eseguita. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Un disinstallatore silenzioso non mostra finestre. Un'applicazione senza disinstallatore silenzioso esegue il proprio disinstallatore con le sue finestre. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} verranno eseguite, {1} ignorate |
| `Confirm_Start` | Uninstall ({0}) | Disinstalla ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Nessuna applicazione selezionata può essere disinstallata. |
| `Plan_WillRun` | Will run | Verrà eseguita |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | L'applicazione è un componente di sistema, oppure serve a Windows o a un'altra applicazione, oppure il suo programma di installazione la segna come protetta. |
| `Outcome_Skipped` | Skipped | Ignorata |
| `Outcome_Protected` | Protected | Protetta |
| `Outcome_Failed` | Failed | Non riuscita |
| `Run_Cancel` | Cancel uninstall | Annulla disinstallazione |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | È stato richiesto l'annullamento. Le applicazioni in attesa vengono ignorate. Un disinstallatore in corso non viene arrestato: l'esecuzione termina quando esso finisce o quando scade il tempo di attesa. |
| `Flow_Cancel` | Cancel | Annulla |
| `Flow_Close` | Close | Chiudi |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Questi elementi sono rimasti dopo la disinstallazione. Controllare ogni elemento prima di eliminarlo. Gli elementi con affidabilità Buona e Ottima sono selezionati. Un elemento protetto non viene mai eliminato. |
| `Leftovers_SelectGood` | Select Good and Very good | Seleziona Buona e Ottima |
| `Leftovers_SelectNone` | Select none | Deseleziona |
| `Leftovers_Delete` | Delete {0} selected | Elimina {0} selezionati |
| `Leftovers_KeepAll` | Keep all and close | Conserva tutto e chiudi |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Protetto, mai eliminato: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Ho esaminato gli elementi selezionati con affidabilità inferiore a Buona (numero: {0}). Eliminarli. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Affidabilità troppo bassa, mai eliminato |
| `Confirm_StartSimulation` | Simulate ({0}) | Simula ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | L'esecuzione è solo simulata. Nessun disinstallatore e nessun comando si avvia, non si crea alcun punto di ripristino e non si elimina nulla. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Ora può essere eseguita solo una simulazione. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | La ricerca segue una simulazione. Le applicazioni sono ancora installate, quindi non si elimina nulla. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: prima della disinstallazione delle applicazioni ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Arrestare i programmi elencati ({0})? Il lavoro non salvato in essi va perso. |
| `Stop_Yes` | Stop the programs | Arresta i programmi |
| `Stop_No` | Do not stop | Non arrestare |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Chiudere questi programmi e ricominciare, oppure confermare che si continua. Una simulazione non arresta alcun programma. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Chiudere il programma e riavviarlo con i diritti di amministratore? Le caselle selezionate nell'elenco non vengono conservate. Windows può chiedere di consentire l'avvio. |
| `Chip_Verified` | Verified | Verificate |
| `Chip_Unverified` | Unverified | Non verificate |
| `Certificate_NoCertificate` | No certificate | Senza firma |

## ja

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | アンインストール |
| `Command_UninstallQuietly` | Uninstall quietly | サイレントアンインストール |
| `Details_UninstallSelected` | Uninstall selected | 選択項目をアンインストール |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | 選択したアプリケーションをアンインストールします。先に確認画面が表示されます。 |
| `Flow_ConfirmTitle` | Uninstall applications | アプリケーションのアンインストール |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | 続ける前に一覧を確認してください。状態が「実行します」のアプリケーションだけがアンインストールされます。スキップされたアプリケーションは実行されません。 |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | サイレントアンインストーラーはダイアログを表示しません。サイレントアンインストーラーがないアプリケーションは、自身のアンインストーラーをダイアログ付きで実行します。 |
| `Confirm_Summary` | {0} will run, {1} skipped | 実行 {0} 件、スキップ {1} 件 |
| `Confirm_Start` | Uninstall ({0}) | {0} 件をアンインストール |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | アンインストールできる選択済みアプリケーションはありません。 |
| `Plan_WillRun` | Will run | 実行します |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | このアプリケーションはシステム構成要素であるか、Windows や他のアプリケーションが必要としているか、インストーラーが保護と指定しています。 |
| `Outcome_Skipped` | Skipped | スキップ |
| `Outcome_Protected` | Protected | 保護 |
| `Outcome_Failed` | Failed | 失敗 |
| `Run_Cancel` | Cancel uninstall | アンインストールを中止 |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | 中止が要求されました。待機中のアプリケーションはスキップされます。実行中のアンインストーラーは停止されません。実行は、それが終了するか、待機時間が切れると終わります。 |
| `Flow_Cancel` | Cancel | キャンセル |
| `Flow_Close` | Close | 閉じる |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | これらの項目はアンインストール後に残っています。削除する前に各項目を確認してください。信頼度が「良好」と「非常に良好」の項目は選択済みです。保護された項目は削除されません。 |
| `Leftovers_SelectGood` | Select Good and Very good | 良好と非常に良好を選択 |
| `Leftovers_SelectNone` | Select none | 選択解除 |
| `Leftovers_Delete` | Delete {0} selected | 選択した {0} 件を削除 |
| `Leftovers_KeepAll` | Keep all and close | すべて残して閉じる |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | 保護されているため削除されません: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | 信頼度が「良好」未満の選択項目 {0} 件を確認しました。これらも削除します。 |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | 信頼度が低いため削除されません |
| `Confirm_StartSimulation` | Simulate ({0}) | {0} 件をシミュレーション |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | 実行は模擬のみです。アンインストーラーもコマンドも起動せず、復元ポイントも作成せず、何も削除しません。 |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | 現在はシミュレーションだけ実行できます。{0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | この検索はシミュレーションの後です。アプリケーションはまだインストールされているため、何も削除されません。 |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: {0} 件のアプリケーションをアンインストールする前 |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | 一覧の {0} 個のプログラムを停止しますか? 保存していない作業は失われます。 |
| `Stop_Yes` | Stop the programs | プログラムを停止する |
| `Stop_No` | Do not stop | 停止しない |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | これらのプログラムを閉じてからやり直すか、続行することを確認してください。シミュレーションはプログラムを停止しません。 |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | プログラムを閉じて、管理者権限で再び起動しますか? 一覧のチェックは保持されません。Windows が起動の許可を求める場合があります。 |
| `Chip_Verified` | Verified | 検証済み |
| `Chip_Unverified` | Unverified | 未検証 |
| `Certificate_NoCertificate` | No certificate | 証明書なし |

## ko

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | 제거 |
| `Command_UninstallQuietly` | Uninstall quietly | 조용히 제거 |
| `Details_UninstallSelected` | Uninstall selected | 선택 항목 제거 |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | 선택한 응용 프로그램을 제거합니다. 먼저 확인 창이 나타납니다. |
| `Flow_ConfirmTitle` | Uninstall applications | 응용 프로그램 제거 |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | 계속하기 전에 목록을 확인하세요. 상태가 "실행 예정"인 응용 프로그램만 제거됩니다. 건너뛴 응용 프로그램은 실행되지 않습니다. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | 조용한 제거 프로그램은 대화 상자를 표시하지 않습니다. 조용한 제거 프로그램이 없는 응용 프로그램은 자체 제거 프로그램을 대화 상자와 함께 실행합니다. |
| `Confirm_Summary` | {0} will run, {1} skipped | 실행 예정 {0}개, 건너뜀 {1}개 |
| `Confirm_Start` | Uninstall ({0}) | {0}개 제거 |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | 제거할 수 있는 선택된 응용 프로그램이 없습니다. |
| `Plan_WillRun` | Will run | 실행 예정 |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | 이 응용 프로그램은 시스템 구성 요소이거나, Windows 또는 다른 응용 프로그램이 필요로 하거나, 설치 프로그램이 보호됨으로 표시했습니다. |
| `Outcome_Skipped` | Skipped | 건너뜀 |
| `Outcome_Protected` | Protected | 보호됨 |
| `Outcome_Failed` | Failed | 실패 |
| `Run_Cancel` | Cancel uninstall | 제거 취소 |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | 취소가 요청되었습니다. 대기 중인 응용 프로그램은 건너뜁니다. 실행 중인 제거 프로그램은 중지되지 않습니다. 실행은 제거 프로그램이 끝나거나 대기 시간이 지나면 끝납니다. |
| `Flow_Cancel` | Cancel | 취소 |
| `Flow_Close` | Close | 닫기 |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | 이 항목들은 제거 후에 남았습니다. 삭제하기 전에 각 항목을 확인하세요. 신뢰도가 "좋음"과 "매우 좋음"인 항목은 선택되어 있습니다. 보호된 항목은 삭제되지 않습니다. |
| `Leftovers_SelectGood` | Select Good and Very good | 좋음과 매우 좋음 선택 |
| `Leftovers_SelectNone` | Select none | 선택 해제 |
| `Leftovers_Delete` | Delete {0} selected | 선택한 {0}개 삭제 |
| `Leftovers_KeepAll` | Keep all and close | 모두 두고 닫기 |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | 보호됨, 삭제하지 않음: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | 신뢰도가 "좋음"보다 낮은 선택 항목 {0}개를 확인했습니다. 이것들도 삭제합니다. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | 신뢰도가 너무 낮아 삭제하지 않음 |
| `Confirm_StartSimulation` | Simulate ({0}) | {0}개 시뮬레이션 |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | 실행을 흉내만 냅니다. 제거 프로그램과 명령은 시작되지 않고, 복원 지점도 만들지 않으며, 아무것도 삭제하지 않습니다. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | 지금은 시뮬레이션만 실행할 수 있습니다. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | 이 검색은 시뮬레이션 뒤에 실행됩니다. 응용 프로그램은 아직 설치되어 있으므로 아무것도 삭제하지 않습니다. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: 응용 프로그램 {0}개 제거 전 |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | 나열된 프로그램 {0}개를 중지하시겠습니까? 저장하지 않은 작업은 사라집니다. |
| `Stop_Yes` | Stop the programs | 프로그램 중지 |
| `Stop_No` | Do not stop | 중지 안 함 |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | 이 프로그램들을 닫고 실행을 다시 시작하거나, 계속한다고 확인하세요. 시뮬레이션은 프로그램을 중지하지 않습니다. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | 프로그램을 닫고 관리자 권한으로 다시 시작하시겠습니까? 목록의 선택 표시는 유지되지 않습니다. Windows가 시작을 허용할지 물을 수 있습니다. |
| `Chip_Verified` | Verified | 검증됨 |
| `Chip_Unverified` | Unverified | 검증되지 않음 |
| `Certificate_NoCertificate` | No certificate | 인증서 없음 |

## nl

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | De-installeren |
| `Command_UninstallQuietly` | Uninstall quietly | Stil de-installeren |
| `Details_UninstallSelected` | Uninstall selected | Selectie de-installeren |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | De geselecteerde toepassingen de-installeren. Eerst verschijnt een bevestiging. |
| `Flow_ConfirmTitle` | Uninstall applications | Toepassingen de-installeren |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Controleer de lijst voordat u doorgaat. Alleen een toepassing met de status "Wordt uitgevoerd" wordt gede-installeerd. Een overgeslagen toepassing wordt nooit uitgevoerd. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Een stil de-installatieprogramma toont geen vensters. Een toepassing zonder stil de-installatieprogramma voert haar eigen de-installatieprogramma uit, met vensters. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} worden uitgevoerd, {1} overgeslagen |
| `Confirm_Start` | Uninstall ({0}) | De-installeren ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Geen enkele geselecteerde toepassing kan worden gede-installeerd. |
| `Plan_WillRun` | Will run | Wordt uitgevoerd |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | De toepassing is een systeemonderdeel, of Windows of een andere toepassing heeft haar nodig, of haar installatieprogramma markeert haar als beveiligd. |
| `Outcome_Skipped` | Skipped | Overgeslagen |
| `Outcome_Protected` | Protected | Beveiligd |
| `Outcome_Failed` | Failed | Mislukt |
| `Run_Cancel` | Cancel uninstall | De-installatie annuleren |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Er is een annulering aangevraagd. De wachtende toepassingen worden overgeslagen. Een actief de-installatieprogramma wordt niet gestopt: de uitvoering eindigt wanneer het klaar is of wanneer de wachttijd afloopt. |
| `Flow_Cancel` | Cancel | Annuleren |
| `Flow_Close` | Close | Sluiten |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Deze items zijn na de de-installatie blijven staan. Controleer elk item voordat u het verwijdert. De items met de betrouwbaarheid Goed en Zeer goed zijn geselecteerd. Een beveiligd item wordt nooit verwijderd. |
| `Leftovers_SelectGood` | Select Good and Very good | Goed en Zeer goed selecteren |
| `Leftovers_SelectNone` | Select none | Niets selecteren |
| `Leftovers_Delete` | Delete {0} selected | {0} geselecteerde verwijderen |
| `Leftovers_KeepAll` | Keep all and close | Alles houden en sluiten |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Beveiligd, nooit verwijderd: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Ik heb de geselecteerde items met een betrouwbaarheid lager dan Goed onderzocht (aantal: {0}). Verwijder ze ook. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Betrouwbaarheid te laag, nooit verwijderd |
| `Confirm_StartSimulation` | Simulate ({0}) | Simuleren ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | De uitvoering wordt alleen nagespeeld. Er start geen de-installatieprogramma en geen opdracht, er wordt geen herstelpunt gemaakt en er wordt niets verwijderd. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Nu kan alleen een simulatie worden uitgevoerd. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Het zoeken volgt op een simulatie. De toepassingen zijn nog geïnstalleerd, dus er wordt niets verwijderd. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: voor de de-installatie van de toepassingen ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | De genoemde programma's stoppen ({0})? Niet-opgeslagen werk daarin gaat verloren. |
| `Stop_Yes` | Stop the programs | De programma's stoppen |
| `Stop_No` | Do not stop | Niet stoppen |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Sluit deze programma's en begin opnieuw, of bevestig dat u doorgaat. Een simulatie stopt geen enkel programma. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Het programma sluiten en opnieuw starten met administratorrechten? De vinkjes in de lijst blijven niet bewaard. Windows kan vragen de start toe te staan. |
| `Chip_Verified` | Verified | Geverifieerd |
| `Chip_Unverified` | Unverified | Niet geverifieerd |
| `Certificate_NoCertificate` | No certificate | Geen certificaat |

## pl

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Odinstaluj |
| `Command_UninstallQuietly` | Uninstall quietly | Odinstaluj po cichu |
| `Details_UninstallSelected` | Uninstall selected | Odinstaluj zaznaczone |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Odinstaluj zaznaczone aplikacje. Najpierw pojawi się potwierdzenie. |
| `Flow_ConfirmTitle` | Uninstall applications | Odinstaluj aplikacje |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Sprawdź listę, zanim przejdziesz dalej. Odinstalowana zostanie tylko aplikacja ze stanem „Do uruchomienia”. Pominięta aplikacja nigdy się nie uruchomi. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Cichy dezinstalator nie pokazuje okien. Aplikacja bez niego uruchamia własny dezinstalator wraz z jego oknami. |
| `Confirm_Summary` | {0} will run, {1} skipped | Do uruchomienia: {0}, pominięto: {1} |
| `Confirm_Start` | Uninstall ({0}) | Odinstaluj ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Nie można odinstalować żadnej z zaznaczonych aplikacji. |
| `Plan_WillRun` | Will run | Do uruchomienia |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Aplikacja jest składnikiem systemu albo potrzebuje jej Windows lub inna aplikacja, albo jej instalator oznacza ją jako chronioną. |
| `Outcome_Skipped` | Skipped | Pominięto |
| `Outcome_Protected` | Protected | Chroniona |
| `Outcome_Failed` | Failed | Niepowodzenie |
| `Run_Cancel` | Cancel uninstall | Anuluj odinstalowanie |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Zażądano anulowania. Oczekujące aplikacje zostaną pominięte. Działający dezinstalator nie zostanie zatrzymany: przebieg kończy się, gdy dezinstalator skończy lub gdy minie czas oczekiwania. |
| `Flow_Cancel` | Cancel | Anuluj |
| `Flow_Close` | Close | Zamknij |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Te elementy pozostały po odinstalowaniu. Sprawdź każdy element, zanim go usuniesz. Elementy z oceną Dobre i Bardzo dobre są zaznaczone. Chroniony element nigdy nie jest usuwany. |
| `Leftovers_SelectGood` | Select Good and Very good | Zaznacz Dobre i Bardzo dobre |
| `Leftovers_SelectNone` | Select none | Odznacz wszystko |
| `Leftovers_Delete` | Delete {0} selected | Usuń zaznaczone: {0} |
| `Leftovers_KeepAll` | Keep all and close | Zachowaj wszystko i zamknij |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Chroniony, nigdy nie jest usuwany: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Sprawdziłem zaznaczone elementy (liczba: {0}) z pewnością niższą niż Dobre. Usuń je także. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Zbyt niska pewność, nigdy nie jest usuwany |
| `Confirm_StartSimulation` | Simulate ({0}) | Symuluj ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Przebieg jest tylko odgrywany. Nie startuje żaden dezinstalator ani polecenie, nie powstaje punkt przywracania i nic nie jest usuwane. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Teraz można uruchomić tylko symulację. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Skanowanie następuje po symulacji. Aplikacje nadal są zainstalowane, więc nic nie zostanie usunięte. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: przed odinstalowaniem aplikacji (liczba: {0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Zatrzymać wymienione programy (liczba: {0})? Praca w nich, której nie zapisano, zostanie utracona. |
| `Stop_Yes` | Stop the programs | Zatrzymaj programy |
| `Stop_No` | Do not stop | Nie zatrzymuj |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Zamknij te programy i zacznij od nowa albo potwierdź, że chcesz kontynuować. Symulacja nie zatrzymuje żadnego programu. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Zamknąć program i uruchomić go ponownie z uprawnieniami administratora? Zaznaczenia na liście nie zostaną zachowane. Windows może poprosić o zgodę na uruchomienie. |
| `Chip_Verified` | Verified | Zweryfikowane |
| `Chip_Unverified` | Unverified | Niezweryfikowane |
| `Certificate_NoCertificate` | No certificate | Brak certyfikatu |

## pt-BR

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Desinstalar |
| `Command_UninstallQuietly` | Uninstall quietly | Desinstalar em silêncio |
| `Details_UninstallSelected` | Uninstall selected | Desinstalar selecionados |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Desinstala os aplicativos selecionados. Uma confirmação aparece antes. |
| `Flow_ConfirmTitle` | Uninstall applications | Desinstalar aplicativos |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Verifique a lista antes de continuar. Somente um aplicativo com o estado “Será executado” é desinstalado. Um aplicativo ignorado nunca é executado. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Um desinstalador silencioso não mostra janelas. Um aplicativo sem ele executa o próprio desinstalador, com as janelas dele. |
| `Confirm_Summary` | {0} will run, {1} skipped | Serão executados: {0}, ignorados: {1} |
| `Confirm_Start` | Uninstall ({0}) | Desinstalar ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Nenhum aplicativo selecionado pode ser desinstalado. |
| `Plan_WillRun` | Will run | Será executado |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | O aplicativo é um componente do sistema, ou o Windows ou outro aplicativo precisa dele, ou o instalador dele o marca como protegido. |
| `Outcome_Skipped` | Skipped | Ignorado |
| `Outcome_Protected` | Protected | Protegido |
| `Outcome_Failed` | Failed | Falhou |
| `Run_Cancel` | Cancel uninstall | Cancelar desinstalação |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | O cancelamento foi solicitado. Os aplicativos em espera são ignorados. Um desinstalador em execução não é interrompido: a execução termina quando ele acaba ou quando o tempo de espera acaba. |
| `Flow_Cancel` | Cancel | Cancelar |
| `Flow_Close` | Close | Fechar |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Estes itens ficaram após a desinstalação. Verifique cada item antes de excluir. Os itens com confiança Boa e Muito boa estão selecionados. Um item protegido nunca é excluído. |
| `Leftovers_SelectGood` | Select Good and Very good | Selecionar Boa e Muito boa |
| `Leftovers_SelectNone` | Select none | Limpar seleção |
| `Leftovers_Delete` | Delete {0} selected | Excluir {0} selecionados |
| `Leftovers_KeepAll` | Keep all and close | Manter tudo e fechar |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Protegido, nunca excluído: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Examinei os itens selecionados com confiança abaixo de Boa (quantidade: {0}). Excluir também. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Confiança baixa demais, nunca excluído |
| `Confirm_StartSimulation` | Simulate ({0}) | Simular ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | A execução é apenas encenada. Nenhum desinstalador e nenhum comando é iniciado, nenhum ponto de restauração é criado e nada é excluído. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Agora só uma simulação pode ser executada. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | A verificação segue uma simulação. Os aplicativos ainda estão instalados, então nada é excluído. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: antes da desinstalação dos aplicativos ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Encerrar os programas listados ({0})? O trabalho não salvo neles será perdido. |
| `Stop_Yes` | Stop the programs | Encerrar os programas |
| `Stop_No` | Do not stop | Não encerrar |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Feche estes programas e comece de novo, ou confirme que deseja continuar. Uma simulação não interrompe nenhum programa. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Fechar o programa e iniciá-lo de novo com direitos de administrador? As marcas da lista não são mantidas. O Windows pode pedir que você permita o início. |
| `Chip_Verified` | Verified | Verificados |
| `Chip_Unverified` | Unverified | Não verificados |
| `Certificate_NoCertificate` | No certificate | Sem certificado |

## pt

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Desinstalar |
| `Command_UninstallQuietly` | Uninstall quietly | Desinstalar em silêncio |
| `Details_UninstallSelected` | Uninstall selected | Desinstalar selecionados |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Desinstala as aplicações selecionadas. Uma confirmação aparece antes. |
| `Flow_ConfirmTitle` | Uninstall applications | Desinstalar aplicações |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Verifique a lista antes de continuar. Só uma aplicação com o estado “Será executado” é desinstalada. Uma aplicação ignorada nunca é executada. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Um desinstalador silencioso não mostra janelas. Uma aplicação sem ele executa o próprio desinstalador, com as janelas dele. |
| `Confirm_Summary` | {0} will run, {1} skipped | Serão executadas: {0}, ignoradas: {1} |
| `Confirm_Start` | Uninstall ({0}) | Desinstalar ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Nenhuma aplicação selecionada pode ser desinstalada. |
| `Plan_WillRun` | Will run | Será executado |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | A aplicação é um componente do sistema, ou o Windows ou outra aplicação precisa dela, ou o instalador dela marca-a como protegida. |
| `Outcome_Skipped` | Skipped | Ignorado |
| `Outcome_Protected` | Protected | Protegido |
| `Outcome_Failed` | Failed | Falhou |
| `Run_Cancel` | Cancel uninstall | Cancelar desinstalação |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | O cancelamento foi pedido. As aplicações em espera são ignoradas. Um desinstalador em execução não é parado: a execução termina quando ele acaba ou quando o tempo de espera acaba. |
| `Flow_Cancel` | Cancel | Cancelar |
| `Flow_Close` | Close | Fechar |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Estes itens ficaram após a desinstalação. Verifique cada item antes de o eliminar. Os itens com confiança Boa e Muito boa estão selecionados. Um item protegido nunca é eliminado. |
| `Leftovers_SelectGood` | Select Good and Very good | Selecionar Boa e Muito boa |
| `Leftovers_SelectNone` | Select none | Limpar seleção |
| `Leftovers_Delete` | Delete {0} selected | Eliminar {0} selecionados |
| `Leftovers_KeepAll` | Keep all and close | Manter tudo e fechar |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Protegido, nunca eliminado: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Examinei os itens selecionados com confiança abaixo de Boa (quantidade: {0}). Eliminar também. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Confiança demasiado baixa, nunca eliminado |
| `Confirm_StartSimulation` | Simulate ({0}) | Simular ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | A execução é apenas encenada. Nenhum desinstalador e nenhum comando é iniciado, nenhum ponto de restauro é criado e nada é eliminado. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Agora só pode ser executada uma simulação. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | A análise segue uma simulação. As aplicações ainda estão instaladas, por isso nada é eliminado. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: antes da desinstalação das aplicações ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Parar os programas listados ({0})? O trabalho não guardado neles será perdido. |
| `Stop_Yes` | Stop the programs | Parar os programas |
| `Stop_No` | Do not stop | Não parar |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Feche estes programas e comece de novo, ou confirme que pretende continuar. Uma simulação não pára nenhum programa. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Fechar o programa e iniciá-lo de novo com direitos de administrador? As marcas da lista não são mantidas. O Windows pode pedir-lhe que permita o início. |
| `Chip_Verified` | Verified | Verificados |
| `Chip_Unverified` | Unverified | Não verificados |
| `Certificate_NoCertificate` | No certificate | Sem certificado |

## ru

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Удалить |
| `Command_UninstallQuietly` | Uninstall quietly | Тихое удаление |
| `Details_UninstallSelected` | Uninstall selected | Удалить выбранные |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Деинсталлировать выбранные приложения. Сначала появится запрос подтверждения. |
| `Flow_ConfirmTitle` | Uninstall applications | Деинсталляция приложений |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Проверьте список, прежде чем продолжить. Деинсталлируется только приложение в состоянии «Будет запущено». Пропущенное приложение не запускается никогда. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Тихий деинсталлятор не показывает окон. Приложение без него запускает свой деинсталлятор вместе с его окнами. |
| `Confirm_Summary` | {0} will run, {1} skipped | Будет запущено: {0}, пропущено: {1} |
| `Confirm_Start` | Uninstall ({0}) | Деинсталлировать: {0} |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Ни одно из выбранных приложений нельзя деинсталлировать. |
| `Plan_WillRun` | Will run | Будет запущено |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Приложение является системным компонентом, или оно нужно Windows или другому приложению, или его установщик помечает его как защищённое. |
| `Outcome_Skipped` | Skipped | Пропущено |
| `Outcome_Protected` | Protected | Защищено |
| `Outcome_Failed` | Failed | Сбой |
| `Run_Cancel` | Cancel uninstall | Отменить деинсталляцию |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Запрошена отмена. Ожидающие приложения будут пропущены. Работающий деинсталлятор не останавливается: запуск завершается, когда деинсталлятор закончит или когда истечёт время ожидания. |
| `Flow_Cancel` | Cancel | Отмена |
| `Flow_Close` | Close | Закрыть |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Эти элементы остались после деинсталляции. Проверьте каждый элемент, прежде чем удалять его. Элементы с оценкой «Хорошая» и «Очень хорошая» выбраны. Защищённый элемент не удаляется никогда. |
| `Leftovers_SelectGood` | Select Good and Very good | Выбрать «Хорошая» и «Очень хорошая» |
| `Leftovers_SelectNone` | Select none | Снять выбор |
| `Leftovers_Delete` | Delete {0} selected | Удалить выбранные: {0} |
| `Leftovers_KeepAll` | Keep all and close | Оставить всё и закрыть |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Защищён, не удаляется никогда: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Я проверил выбранные элементы ({0}) с оценкой ниже «Хорошая». Удалить и их. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Оценка слишком низкая, не удаляется никогда |
| `Confirm_StartSimulation` | Simulate ({0}) | Имитировать: {0} |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Запуск только имитируется. Ни один деинсталлятор и ни одна команда не запускаются, точка восстановления не создаётся, ничего не удаляется. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Сейчас можно запустить только имитацию. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Поиск выполняется после имитации. Приложения всё ещё установлены, поэтому ничего не удаляется. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: перед деинсталляцией приложений ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Остановить перечисленные программы ({0})? Несохранённая работа в них будет потеряна. |
| `Stop_Yes` | Stop the programs | Остановить программы |
| `Stop_No` | Do not stop | Не останавливать |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Закройте эти программы и начните заново или подтвердите, что хотите продолжить. Имитация не останавливает программы. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Закрыть программу и запустить её снова с правами администратора? Отметки в списке не сохранятся. Windows может запросить разрешение на запуск. |
| `Chip_Verified` | Verified | Проверенные |
| `Chip_Unverified` | Unverified | Непроверенные |
| `Certificate_NoCertificate` | No certificate | Без сертиф. |

## sl

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Odstrani |
| `Command_UninstallQuietly` | Uninstall quietly | Tiho odstrani |
| `Details_UninstallSelected` | Uninstall selected | Odstrani izbrano |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Odstrani izbrane aplikacije. Najprej se prikaže potrditev. |
| `Flow_ConfirmTitle` | Uninstall applications | Odstranjevanje aplikacij |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Preglejte seznam, preden nadaljujete. Odstrani se samo aplikacija s stanjem »Se bo izvedlo«. Preskočena aplikacija se nikoli ne zažene. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Tihi odstranjevalec ne prikaže oken. Aplikacija brez njega zažene lasten odstranjevalec z njegovimi okni. |
| `Confirm_Summary` | {0} will run, {1} skipped | Se bo izvedlo: {0}, preskočeno: {1} |
| `Confirm_Start` | Uninstall ({0}) | Odstrani: {0} |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Nobene izbrane aplikacije ni mogoče odstraniti. |
| `Plan_WillRun` | Will run | Se bo izvedlo |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Aplikacija je sistemska komponenta, ali jo potrebuje Windows ali druga aplikacija, ali pa jo namestitveni program označuje kot zaščiteno. |
| `Outcome_Skipped` | Skipped | Preskočeno |
| `Outcome_Protected` | Protected | Zaščiteno |
| `Outcome_Failed` | Failed | Ni uspelo |
| `Run_Cancel` | Cancel uninstall | Prekliči odstranjevanje |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Preklic je zahtevan. Čakajoče aplikacije so preskočene. Odstranjevalec, ki teče, se ne ustavi. Zagon se konča, ko odstranjevalec konča ali ko poteče čas čakanja. |
| `Flow_Cancel` | Cancel | Prekliči |
| `Flow_Close` | Close | Zapri |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Ti elementi so ostali po odstranitvi. Preglejte vsak element, preden ga izbrišete. Elementi z zaupanjem Dobro in Zelo dobro so izbrani. Zaščiten element se nikoli ne izbriše. |
| `Leftovers_SelectGood` | Select Good and Very good | Izberi Dobro in Zelo dobro |
| `Leftovers_SelectNone` | Select none | Počisti izbor |
| `Leftovers_Delete` | Delete {0} selected | Izbriši izbrano: {0} |
| `Leftovers_KeepAll` | Keep all and close | Obdrži vse in zapri |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Zaščiteno, nikoli se ne izbriše: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Pregledal sem izbrane elemente ({0}) z zaupanjem pod Dobro. Izbriši tudi te. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Zaupanje je prenizko, nikoli se ne izbriše |
| `Confirm_StartSimulation` | Simulate ({0}) | Simuliraj: {0} |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Zagon se samo odigra. Noben odstranjevalec in noben ukaz se ne zažene, obnovitvena točka se ne ustvari in nič se ne izbriše. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Zdaj je mogoča samo simulacija. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Iskanje poteka po simulaciji. Aplikacije so še nameščene, zato se nič ne izbriše. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: pred odstranitvijo aplikacij ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Ustavim navedene programe ({0})? Neshranjeno delo v njih bo izgubljeno. |
| `Stop_Yes` | Stop the programs | Ustavi programe |
| `Stop_No` | Do not stop | Ne ustavi |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Zaprite te programe in začnite znova ali potrdite, da nadaljujete. Simulacija ne ustavi nobenega programa. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Zaprem program in ga znova zaženem s skrbniškimi pravicami? Kljukice na seznamu se ne ohranijo. Windows vas lahko vpraša za dovoljenje. |
| `Chip_Verified` | Verified | Preverjeno |
| `Chip_Unverified` | Unverified | Nepreverjeno |
| `Certificate_NoCertificate` | No certificate | Brez potrdila |

## sv

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Avinstallera |
| `Command_UninstallQuietly` | Uninstall quietly | Tyst avinstallation |
| `Details_UninstallSelected` | Uninstall selected | Avinstallera markerade |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Avinstallera de markerade programmen. Först visas en bekräftelse. |
| `Flow_ConfirmTitle` | Uninstall applications | Avinstallera program |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Kontrollera listan innan du fortsätter. Bara ett program med läget ”Ska köras” avinstalleras. Ett överhoppat program körs aldrig. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | En tyst avinstallerare visar inga dialogrutor. Ett program utan tyst avinstallerare kör sin egen avinstallerare med dess dialogrutor. |
| `Confirm_Summary` | {0} will run, {1} skipped | Ska köras: {0}, hoppas över: {1} |
| `Confirm_Start` | Uninstall ({0}) | Avinstallera ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Inget markerat program kan avinstalleras. |
| `Plan_WillRun` | Will run | Ska köras |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Programmet är en systemkomponent, eller Windows eller ett annat program behöver det, eller dess installationsprogram markerar det som skyddat. |
| `Outcome_Skipped` | Skipped | Hoppades över |
| `Outcome_Protected` | Protected | Skyddad |
| `Outcome_Failed` | Failed | Misslyckades |
| `Run_Cancel` | Cancel uninstall | Avbryt avinstallationen |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Ett avbrott begärdes. Väntande program hoppas över. En avinstallerare som körs stoppas inte. Körningen slutar när den blir klar eller när väntetiden tar slut. |
| `Flow_Cancel` | Cancel | Avbryt |
| `Flow_Close` | Close | Stäng |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | De här posterna fanns kvar efter avinstallationen. Kontrollera varje post innan du tar bort den. Posterna med säkerheten Bra och Mycket bra är markerade. En skyddad post tas aldrig bort. |
| `Leftovers_SelectGood` | Select Good and Very good | Markera Bra och Mycket bra |
| `Leftovers_SelectNone` | Select none | Avmarkera alla |
| `Leftovers_Delete` | Delete {0} selected | Ta bort {0} markerade |
| `Leftovers_KeepAll` | Keep all and close | Behåll alla och stäng |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Skyddad, tas aldrig bort: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Jag har granskat de markerade posterna med säkerhet under Bra (antal: {0}). Ta bort dem också. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Säkerheten är för låg, tas aldrig bort |
| `Confirm_StartSimulation` | Simulate ({0}) | Simulera ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Körningen spelas bara upp. Ingen avinstallerare och inget kommando startar, ingen återställningspunkt skapas och inget tas bort. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Nu kan bara en simulering köras. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Sökningen följer en simulering. Programmen är fortfarande installerade, så inget tas bort. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: före avinstallationen av programmen ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Stoppa de listade programmen ({0})? Osparat arbete i dem går förlorat. |
| `Stop_Yes` | Stop the programs | Stoppa programmen |
| `Stop_No` | Do not stop | Stoppa inte |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Stäng de här programmen och börja om, eller bekräfta att du fortsätter. En simulering stoppar inget program. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Stäng programmet och starta det igen med administratörsrättigheter? Bockarna i listan sparas inte. Windows kan be dig tillåta starten. |
| `Chip_Verified` | Verified | Verifierad |
| `Chip_Unverified` | Unverified | Overifierad |
| `Certificate_NoCertificate` | No certificate | Inget certifikat |

## tr

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Kaldır |
| `Command_UninstallQuietly` | Uninstall quietly | Sessiz kaldır |
| `Details_UninstallSelected` | Uninstall selected | Seçilenleri kaldır |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Seçilen uygulamaları kaldırır. Önce bir onay gösterilir. |
| `Flow_ConfirmTitle` | Uninstall applications | Uygulamaları kaldır |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Devam etmeden önce listeyi denetleyin. Yalnızca durumu "Çalışacak" olan uygulama kaldırılır. Atlanan uygulama hiç çalıştırılmaz. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Sessiz kaldırıcı hiçbir pencere göstermez. Sessiz kaldırıcısı olmayan uygulama kendi kaldırıcısını pencereleriyle çalıştırır. |
| `Confirm_Summary` | {0} will run, {1} skipped | Çalışacak: {0}, atlanacak: {1} |
| `Confirm_Start` | Uninstall ({0}) | Kaldır: {0} |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Seçilen hiçbir uygulama kaldırılamaz. |
| `Plan_WillRun` | Will run | Çalışacak |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Uygulama bir sistem bileşenidir, ya da Windows veya başka bir uygulama onu gerektirir, ya da yükleyicisi onu korumalı olarak işaretler. |
| `Outcome_Skipped` | Skipped | Atlandı |
| `Outcome_Protected` | Protected | Korunuyor |
| `Outcome_Failed` | Failed | Başarısız |
| `Run_Cancel` | Cancel uninstall | Kaldırmayı iptal et |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | İptal istendi. Bekleyen uygulamalar atlanır. Çalışan kaldırıcı durdurulmaz: çalışma, kaldırıcı bitince veya bekleme süresi dolunca sona erer. |
| `Flow_Cancel` | Cancel | İptal |
| `Flow_Close` | Close | Kapat |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Bu öğeler kaldırmadan sonra kaldı. Silmeden önce her öğeyi denetleyin. Güven düzeyi İyi ve Çok iyi olan öğeler seçilidir. Korunan öğe asla silinmez. |
| `Leftovers_SelectGood` | Select Good and Very good | İyi ve Çok iyi olanları seç |
| `Leftovers_SelectNone` | Select none | Seçimi kaldır |
| `Leftovers_Delete` | Delete {0} selected | Seçilen {0} öğeyi sil |
| `Leftovers_KeepAll` | Keep all and close | Hepsini koru ve kapat |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Korunuyor, asla silinmez: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Güven düzeyi İyi'nin altında olan {0} seçili öğeyi inceledim. Bunları da sil. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Güven düzeyi çok düşük, asla silinmez |
| `Confirm_StartSimulation` | Simulate ({0}) | Simüle et: {0} |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Çalıştırma yalnızca canlandırılır. Hiçbir kaldırıcı ve hiçbir komut başlamaz, geri yükleme noktası oluşturulmaz ve hiçbir şey silinmez. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Şimdi yalnızca simülasyon çalışabilir. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Tarama bir simülasyonu izler. Uygulamalar hâlâ yüklü, bu yüzden hiçbir şey silinmez. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: {0} uygulamanın kaldırılmasından önce |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Listelenen {0} program durdurulsun mu? Bunlardaki kaydedilmemiş çalışma kaybolur. |
| `Stop_Yes` | Stop the programs | Programları durdur |
| `Stop_No` | Do not stop | Durdurma |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Bu programları kapatıp yeniden başlayın veya devam ettiğinizi onaylayın. Simülasyon hiçbir programı durdurmaz. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Program kapatılıp yönetici haklarıyla yeniden başlatılsın mı? Listedeki işaretler korunmaz. Windows başlatmaya izin vermenizi isteyebilir. |
| `Chip_Verified` | Verified | Doğrulandı |
| `Chip_Unverified` | Unverified | Doğrulanmadı |
| `Certificate_NoCertificate` | No certificate | Sertifika yok |

## uk

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Видалити |
| `Command_UninstallQuietly` | Uninstall quietly | Тихо видалити |
| `Details_UninstallSelected` | Uninstall selected | Видалити вибрані |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Видаляє вибрані програми. Спершу з'являється підтвердження. |
| `Flow_ConfirmTitle` | Uninstall applications | Видалення програм |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Перевірте список, перш ніж продовжити. Видаляється лише програма зі станом «Буде запущено». Пропущена програма не запускається ніколи. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Тихий деінсталятор не показує діалогових вікон. Програма без нього запускає власний деінсталятор з його вікнами. |
| `Confirm_Summary` | {0} will run, {1} skipped | Буде запущено: {0}, пропущено: {1} |
| `Confirm_Start` | Uninstall ({0}) | Видалити: {0} |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Жодну вибрану програму не можна видалити. |
| `Plan_WillRun` | Will run | Буде запущено |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Програма є системним компонентом, або вона потрібна Windows чи іншій програмі, або її інсталятор позначає її як захищену. |
| `Outcome_Skipped` | Skipped | Пропущено |
| `Outcome_Protected` | Protected | Захищено |
| `Outcome_Failed` | Failed | Помилка |
| `Run_Cancel` | Cancel uninstall | Скасувати видалення |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Запит на скасування подано. Програми в черзі пропускаються. Запущений деінсталятор не зупиняється: запуск закінчується, коли він завершиться або коли мине час очікування. |
| `Flow_Cancel` | Cancel | Скасувати |
| `Flow_Close` | Close | Закрити |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Ці елементи залишилися після видалення. Перевірте кожен елемент, перш ніж видаляти його. Елементи з довірою «Добре» і «Дуже добре» вибрано. Захищений елемент не видаляється ніколи. |
| `Leftovers_SelectGood` | Select Good and Very good | Вибрати «Добре» і «Дуже добре» |
| `Leftovers_SelectNone` | Select none | Зняти вибір |
| `Leftovers_Delete` | Delete {0} selected | Видалити вибрані: {0} |
| `Leftovers_KeepAll` | Keep all and close | Залишити все й закрити |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Захищено, не видаляється ніколи: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Я перевірив(-ла) вибрані елементи ({0}) з довірою нижче «Добре». Видалити й їх. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Довіра надто низька, не видаляється ніколи |
| `Confirm_StartSimulation` | Simulate ({0}) | Симулювати: {0} |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Запуск лише імітується. Жоден деінсталятор і жодна команда не запускаються, точка відновлення не створюється, і нічого не видаляється. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Зараз можна виконати лише симуляцію. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Пошук іде після симуляції. Програми ще встановлені, тому нічого не видаляється. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: перед видаленням програм ({0}) |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Зупинити програми зі списку ({0})? Незбережена робота в них буде втрачена. |
| `Stop_Yes` | Stop the programs | Зупинити програми |
| `Stop_No` | Do not stop | Не зупиняти |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Закрийте ці програми й почніть знову або підтвердьте, що продовжуєте. Симуляція не зупиняє жодну програму. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Закрити програму й запустити її знову з правами адміністратора? Позначки в списку не зберігаються. Windows може попросити дозволу на запуск. |
| `Chip_Verified` | Verified | Перевірено |
| `Chip_Unverified` | Unverified | Не перевірено |
| `Certificate_NoCertificate` | No certificate | Без сертиф. |

## vi

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | Gỡ cài đặt |
| `Command_UninstallQuietly` | Uninstall quietly | Gỡ cài đặt yên lặng |
| `Details_UninstallSelected` | Uninstall selected | Gỡ cài đặt mục đã chọn |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | Gỡ cài đặt các ứng dụng đã chọn. Hộp xác nhận hiện trước. |
| `Flow_ConfirmTitle` | Uninstall applications | Gỡ cài đặt ứng dụng |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | Hãy kiểm tra danh sách trước khi tiếp tục. Chỉ ứng dụng có trạng thái “Sẽ chạy” mới được gỡ cài đặt. Ứng dụng bị bỏ qua sẽ không chạy. |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | Trình gỡ yên lặng không hiện hộp thoại. Ứng dụng không có trình gỡ yên lặng sẽ chạy trình gỡ của chính nó, kèm hộp thoại. |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} sẽ chạy, {1} bị bỏ qua |
| `Confirm_Start` | Uninstall ({0}) | Gỡ cài đặt ({0}) |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | Không thể gỡ cài đặt ứng dụng nào đã chọn. |
| `Plan_WillRun` | Will run | Sẽ chạy |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | Ứng dụng là thành phần hệ thống, hoặc Windows hay ứng dụng khác cần nó, hoặc trình cài đặt của nó đánh dấu là được bảo vệ. |
| `Outcome_Skipped` | Skipped | Đã bỏ qua |
| `Outcome_Protected` | Protected | Được bảo vệ |
| `Outcome_Failed` | Failed | Thất bại |
| `Run_Cancel` | Cancel uninstall | Hủy gỡ cài đặt |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | Đã yêu cầu hủy. Các ứng dụng đang chờ sẽ bị bỏ qua. Trình gỡ cài đặt đang chạy không bị dừng: lần chạy kết thúc khi trình gỡ xong hoặc khi hết thời gian chờ. |
| `Flow_Cancel` | Cancel | Hủy |
| `Flow_Close` | Close | Đóng |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | Các mục này còn lại sau khi gỡ cài đặt. Hãy kiểm tra từng mục trước khi xóa. Các mục có độ tin cậy Tốt và Rất tốt đã được chọn. Mục được bảo vệ không bao giờ bị xóa. |
| `Leftovers_SelectGood` | Select Good and Very good | Chọn Tốt và Rất tốt |
| `Leftovers_SelectNone` | Select none | Bỏ chọn tất cả |
| `Leftovers_Delete` | Delete {0} selected | Xóa {0} mục đã chọn |
| `Leftovers_KeepAll` | Keep all and close | Giữ tất cả và đóng |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | Được bảo vệ, không bao giờ bị xóa: {0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | Tôi đã xem {0} mục đã chọn có độ tin cậy dưới mức Tốt. Cũng xóa các mục đó. |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | Độ tin cậy quá thấp, không bao giờ bị xóa |
| `Confirm_StartSimulation` | Simulate ({0}) | Mô phỏng ({0}) |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | Lần chạy chỉ là diễn thử. Không có trình gỡ cài đặt hay lệnh nào khởi động, không tạo điểm khôi phục và không xóa gì. |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | Hiện chỉ có thể mô phỏng. {0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | Việc quét diễn ra sau một mô phỏng. Các ứng dụng vẫn còn được cài đặt, nên không xóa gì. |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller: trước khi gỡ cài đặt {0} ứng dụng |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | Dừng {0} chương trình trong danh sách? Dữ liệu chưa lưu trong các chương trình đó sẽ mất. |
| `Stop_Yes` | Stop the programs | Dừng các chương trình |
| `Stop_No` | Do not stop | Không dừng |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | Hãy đóng các chương trình này rồi bắt đầu lại, hoặc xác nhận để tiếp tục. Mô phỏng không dừng chương trình nào. |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | Đóng chương trình và khởi động lại với quyền quản trị viên? Các dấu chọn trong danh sách sẽ không được giữ lại. Windows có thể hỏi bạn có cho phép khởi động không. |
| `Chip_Verified` | Verified | Đã xác minh |
| `Chip_Unverified` | Unverified | Chưa xác minh |
| `Certificate_NoCertificate` | No certificate | Chưa ký số |

## zh-Hans

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | 卸载 |
| `Command_UninstallQuietly` | Uninstall quietly | 静默卸载 |
| `Details_UninstallSelected` | Uninstall selected | 卸载所选项 |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | 卸载所选应用程序。先显示确认窗口。 |
| `Flow_ConfirmTitle` | Uninstall applications | 卸载应用程序 |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | 继续之前请检查列表。只有状态为“将运行”的应用程序才会被卸载。跳过的应用程序不会运行。 |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | 静默卸载程序不显示对话框。没有静默卸载程序的应用程序会运行自己的卸载程序，并显示其对话框。 |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} 个将运行，{1} 个已跳过 |
| `Confirm_Start` | Uninstall ({0}) | 卸载（{0}） |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | 所选应用程序都无法卸载。 |
| `Plan_WillRun` | Will run | 将运行 |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | 该应用程序是系统组件，或 Windows 或其他应用程序需要它，或其安装程序将它标记为受保护。 |
| `Outcome_Skipped` | Skipped | 已跳过 |
| `Outcome_Protected` | Protected | 受保护 |
| `Outcome_Failed` | Failed | 失败 |
| `Run_Cancel` | Cancel uninstall | 取消卸载 |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | 已请求取消。等待中的应用程序将被跳过。正在运行的卸载程序不会被停止：本次运行在它结束或等待时间到期时结束。 |
| `Flow_Cancel` | Cancel | 取消 |
| `Flow_Close` | Close | 关闭 |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | 这些项目在卸载后仍然存在。删除前请检查每个项目。可信度为“良好”和“很好”的项目已选中。受保护的项目永远不会被删除。 |
| `Leftovers_SelectGood` | Select Good and Very good | 选择良好和很好 |
| `Leftovers_SelectNone` | Select none | 取消全选 |
| `Leftovers_Delete` | Delete {0} selected | 删除所选的 {0} 项 |
| `Leftovers_KeepAll` | Keep all and close | 全部保留并关闭 |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | 受保护，永远不会被删除：{0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | 我已检查所选的 {0} 个可信度低于“良好”的项目。也删除它们。 |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | 可信度太低，永远不会被删除 |
| `Confirm_StartSimulation` | Simulate ({0}) | 模拟（{0}） |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | 本次运行只是演练。不会启动卸载程序或命令，不会创建还原点，也不会删除任何内容。 |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | 现在只能运行模拟。{0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | 此扫描在模拟之后进行。应用程序仍已安装，因此不会删除任何内容。 |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller：卸载 {0} 个应用程序之前 |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | 停止列出的 {0} 个程序吗？其中未保存的工作会丢失。 |
| `Stop_Yes` | Stop the programs | 停止程序 |
| `Stop_No` | Do not stop | 不停止 |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | 请关闭这些程序后重新开始，或确认继续。模拟不会停止任何程序。 |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | 关闭程序并以管理员权限重新启动吗？列表中的勾选不会保留。Windows 可能会询问你是否允许启动。 |
| `Chip_Verified` | Verified | 已验证 |
| `Chip_Unverified` | Unverified | 未验证 |
| `Certificate_NoCertificate` | No certificate | 无证书 |

## zh-Hant

| Key | English | Current text |
|---|---|---|
| `Command_Uninstall` | Uninstall | 解除安裝 |
| `Command_UninstallQuietly` | Uninstall quietly | 靜默解除安裝 |
| `Details_UninstallSelected` | Uninstall selected | 解除安裝所選項目 |
| `Command_UninstallTooltip` | Uninstall the selected applications. A confirmation shows first. | 解除安裝所選的應用程式。先顯示確認視窗。 |
| `Flow_ConfirmTitle` | Uninstall applications | 解除安裝應用程式 |
| `Confirm_Intro` | Check the list before you continue. Only an application with the state "Will run" is uninstalled. A skipped application is never run. | 繼續之前請檢查清單。只有狀態為「將執行」的應用程式才會解除安裝。略過的應用程式不會執行。 |
| `Confirm_QuietHint` | A quiet uninstaller shows no dialogs. An application without one runs its own uninstaller with its dialogs. | 靜默解除安裝程式不顯示對話方塊。沒有靜默解除安裝程式的應用程式會執行自己的解除安裝程式，並顯示其對話方塊。 |
| `Confirm_Summary` | {0} will run, {1} skipped | {0} 個將執行，{1} 個已略過 |
| `Confirm_Start` | Uninstall ({0}) | 解除安裝（{0}） |
| `Confirm_NothingToRun` | No selected application can be uninstalled. | 所選的應用程式都無法解除安裝。 |
| `Plan_WillRun` | Will run | 將執行 |
| `Reason_Protected` | The application is a system component, or Windows or another application needs it, or its installer marks it as protected. | 此應用程式是系統元件，或 Windows 或其他應用程式需要它，或其安裝程式將它標示為受保護。 |
| `Outcome_Skipped` | Skipped | 已略過 |
| `Outcome_Protected` | Protected | 受保護 |
| `Outcome_Failed` | Failed | 失敗 |
| `Run_Cancel` | Cancel uninstall | 取消解除安裝 |
| `Run_CancelRequested` | A cancel was requested. The waiting applications are skipped. A running uninstaller is not stopped: the run ends when it finishes or when the wait time ends. | 已要求取消。等待中的應用程式會略過。執行中的解除安裝程式不會停止：本次執行在它結束或等待時間到期時結束。 |
| `Flow_Cancel` | Cancel | 取消 |
| `Flow_Close` | Close | 關閉 |
| `Leftovers_Intro` | These items stayed after the uninstall. Check each item before you delete it. The items with the confidence Good and Very good are selected. A protected item is never deleted. | 這些項目在解除安裝後仍然存在。刪除前請檢查每個項目。可信度為「良好」和「很好」的項目已選取。受保護的項目永遠不會刪除。 |
| `Leftovers_SelectGood` | Select Good and Very good | 選取良好和很好 |
| `Leftovers_SelectNone` | Select none | 取消全選 |
| `Leftovers_Delete` | Delete {0} selected | 刪除所選的 {0} 項 |
| `Leftovers_KeepAll` | Keep all and close | 全部保留並關閉 |
| `Leftovers_ProtectedReason` | Protected, never deleted: {0} | 受保護，永遠不會刪除：{0} |
| `Leftovers_ConfirmLow` | I examined the selected items with a confidence below Good (count: {0}). Delete them also. | 我已檢查所選的 {0} 個可信度低於「良好」的項目。也刪除它們。 |
| `Leftovers_TooUncertain` | Confidence too low, never deleted | 可信度太低，永遠不會刪除 |
| `Confirm_StartSimulation` | Simulate ({0}) | 模擬（{0}） |
| `Confirm_SimulateHint` | The run is only acted out. No uninstaller and no command starts, no restore point is made and nothing is deleted. | 本次執行只是演練。不會啟動解除安裝程式或命令，不會建立還原點，也不會刪除任何內容。 |
| `Confirm_SimulationOnly` | Only a simulation can run now. {0} | 現在只能執行模擬。{0} |
| `Leftovers_PreviewOnly` | The scan follows a simulation. The applications are still installed, so nothing is deleted. | 此掃描在模擬之後進行。應用程式仍已安裝，因此不會刪除任何內容。 |
| `RestorePoint_Description` | Bulk Crap Uninstaller: before the uninstall of the applications ({0}) | Bulk Crap Uninstaller：解除安裝 {0} 個應用程式之前 |
| `Stop_Confirm` | Stop the listed programs ({0})? Work in them that is not saved is lost. | 要停止列出的 {0} 個程式嗎？其中未儲存的工作會遺失。 |
| `Stop_Yes` | Stop the programs | 停止程式 |
| `Stop_No` | Do not stop | 不停止 |
| `Confirm_ProcessHint` | Close these programs and start again, or confirm that you continue. A simulation stops no program. | 請關閉這些程式後重新開始，或確認繼續。模擬不會停止任何程式。 |
| `Restart_Question` | Close the program and start it again with administrator rights? The check marks of the list are not kept. Windows can ask you to allow the start. | 要關閉程式並以系統管理員權限重新啟動嗎？清單中的勾選不會保留。Windows 可能會詢問你是否允許啟動。 |
| `Chip_Verified` | Verified | 已驗證 |
| `Chip_Unverified` | Unverified | 未驗證 |
| `Certificate_NoCertificate` | No certificate | 無憑證 |

# Density setting: 5 more texts per language

These five texts belong to the density slider of the settings pane (the label, its tooltip and the three levels). Check them in the same way as the 40 texts above. The slider shows the level name as its value, so each level name must be one short word that a screen reader can say. Keys: Appearance_Density, Appearance_DensityTooltip, Density_Compact, Density_Standard, Density_Comfortable

## ar (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | الكثافة |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | يغيّر ارتفاع الصفوف وعناصر التحكم والمسافات. لا يتغير حجم النص. |
| `Density_Compact` | Compact | مضغوط |
| `Density_Standard` | Standard | قياسي |
| `Density_Comfortable` | Comfortable | مريح |

## cs (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Hustota |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Změní výšku řádků a ovládacích prvků a mezery. Velikost textu se nemění. |
| `Density_Compact` | Compact | Kompaktní |
| `Density_Standard` | Standard | Standardní |
| `Density_Comfortable` | Comfortable | Volná |

## de (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Dichte |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Ändert die Höhe der Zeilen und Steuerelemente und die Abstände. Die Textgröße ändert sich nicht. |
| `Density_Compact` | Compact | Kompakt |
| `Density_Standard` | Standard | Standard |
| `Density_Comfortable` | Comfortable | Komfortabel |

## el (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Πυκνότητα |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Αλλάζει το ύψος των γραμμών και των στοιχείων ελέγχου και τα διαστήματα. Το μέγεθος του κειμένου δεν αλλάζει. |
| `Density_Compact` | Compact | Συμπαγής |
| `Density_Standard` | Standard | Τυπική |
| `Density_Comfortable` | Comfortable | Άνετη |

## es (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Densidad |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Cambia la altura de las filas y los controles y el espaciado. El tamaño del texto no cambia. |
| `Density_Compact` | Compact | Compacta |
| `Density_Standard` | Standard | Estándar |
| `Density_Comfortable` | Comfortable | Cómoda |

## fr (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Densité |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Modifie la hauteur des lignes et des contrôles et les espacements. La taille du texte ne change pas. |
| `Density_Compact` | Compact | Compacte |
| `Density_Standard` | Standard | Standard |
| `Density_Comfortable` | Comfortable | Confortable |

## hu (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Sűrűség |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Módosítja a sorok és a vezérlők magasságát és a távolságokat. A szövegméret nem változik. |
| `Density_Compact` | Compact | Kompakt |
| `Density_Standard` | Standard | Normál |
| `Density_Comfortable` | Comfortable | Kényelmes |

## id (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Kepadatan |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Mengubah tinggi baris dan kontrol serta jarak. Ukuran teks tidak berubah. |
| `Density_Compact` | Compact | Ringkas |
| `Density_Standard` | Standard | Standar |
| `Density_Comfortable` | Comfortable | Nyaman |

## it (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Densità |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Cambia l'altezza delle righe e dei controlli e la spaziatura. La dimensione del testo non cambia. |
| `Density_Compact` | Compact | Compatta |
| `Density_Standard` | Standard | Standard |
| `Density_Comfortable` | Comfortable | Comoda |

## ja (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | 密度 |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | 行とコントロールの高さと間隔を変更します。文字サイズは変わりません。 |
| `Density_Compact` | Compact | コンパクト |
| `Density_Standard` | Standard | 標準 |
| `Density_Comfortable` | Comfortable | ゆったり |

## ko (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | 밀도 |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | 행과 컨트롤의 높이와 간격을 변경합니다. 텍스트 크기는 변경되지 않습니다. |
| `Density_Compact` | Compact | 좁게 |
| `Density_Standard` | Standard | 표준 |
| `Density_Comfortable` | Comfortable | 넓게 |

## nl (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Dichtheid |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Wijzigt de hoogte van rijen en besturingselementen en de tussenruimte. De tekstgrootte verandert niet. |
| `Density_Compact` | Compact | Compact |
| `Density_Standard` | Standard | Standaard |
| `Density_Comfortable` | Comfortable | Ruim |

## pl (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Gęstość |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Zmienia wysokość wierszy i kontrolek oraz odstępy. Rozmiar tekstu się nie zmienia. |
| `Density_Compact` | Compact | Zwarta |
| `Density_Standard` | Standard | Standardowa |
| `Density_Comfortable` | Comfortable | Przestronna |

## pt-BR (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Densidade |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Altera a altura das linhas e dos controles e o espaçamento. O tamanho do texto não muda. |
| `Density_Compact` | Compact | Compacta |
| `Density_Standard` | Standard | Padrão |
| `Density_Comfortable` | Comfortable | Confortável |

## pt (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Densidade |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Altera a altura das linhas e dos controlos e o espaçamento. O tamanho do texto não muda. |
| `Density_Compact` | Compact | Compacta |
| `Density_Standard` | Standard | Padrão |
| `Density_Comfortable` | Comfortable | Confortável |

## ru (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Плотность |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Меняет высоту строк и элементов управления и интервалы. Размер текста не меняется. |
| `Density_Compact` | Compact | Компактная |
| `Density_Standard` | Standard | Стандартная |
| `Density_Comfortable` | Comfortable | Свободная |

## sl (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Gostota |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Spremeni višino vrstic in kontrolnikov ter razmike. Velikost besedila se ne spremeni. |
| `Density_Compact` | Compact | Strnjena |
| `Density_Standard` | Standard | Standardna |
| `Density_Comfortable` | Comfortable | Udobna |

## sv (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Täthet |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Ändrar höjden på rader och kontroller samt avstånden. Textstorleken ändras inte. |
| `Density_Compact` | Compact | Kompakt |
| `Density_Standard` | Standard | Standard |
| `Density_Comfortable` | Comfortable | Luftig |

## tr (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Yoğunluk |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Satırların ve denetimlerin yüksekliğini ve boşlukları değiştirir. Metin boyutu değişmez. |
| `Density_Compact` | Compact | Sıkı |
| `Density_Standard` | Standard | Standart |
| `Density_Comfortable` | Comfortable | Rahat |

## uk (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Щільність |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Змінює висоту рядків і елементів керування та інтервали. Розмір тексту не змінюється. |
| `Density_Compact` | Compact | Компактна |
| `Density_Standard` | Standard | Стандартна |
| `Density_Comfortable` | Comfortable | Вільна |

## vi (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | Mật độ |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | Thay đổi chiều cao của hàng và điều khiển cùng khoảng cách. Cỡ chữ không thay đổi. |
| `Density_Compact` | Compact | Gọn |
| `Density_Standard` | Standard | Tiêu chuẩn |
| `Density_Comfortable` | Comfortable | Thoải mái |

## zh-Hans (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | 密度 |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | 更改行和控件的高度以及间距。文字大小不变。 |
| `Density_Compact` | Compact | 紧凑 |
| `Density_Standard` | Standard | 标准 |
| `Density_Comfortable` | Comfortable | 舒适 |

## zh-Hant (density)

| Key | English | Current text |
|---|---|---|
| `Appearance_Density` | Density | 密度 |
| `Appearance_DensityTooltip` | Changes the height of rows and controls and the spacing. The text size does not change. | 變更列與控制項的高度及間距。文字大小不變。 |
| `Density_Compact` | Compact | 精簡 |
| `Density_Standard` | Standard | 標準 |
| `Density_Comfortable` | Comfortable | 舒適 |

# Icon size and link columns: 14 more texts per language

These 14 texts belong to the icon size setting of the settings pane and to the optional columns Support link and Update link of the list (the two column names, the four menu commands, the three status texts, the setting label with its tooltip, and the three sizes). Check them in the same way as the texts above. A size name must be one short word, because the combo box shows it as its value. The texts are machine translations.

## ar (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | رابط الدعم |
| `Column_UpdateLink` | Update link | رابط التحديث |
| `Command_OpenSupportLink` | Open support link | فتح رابط الدعم |
| `Command_CopySupportLink` | Copy support link | نسخ رابط الدعم |
| `Command_OpenUpdateLink` | Open update link | فتح رابط التحديث |
| `Command_CopyUpdateLink` | Copy update link | نسخ رابط التحديث |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | تم فتح رابط الدعم الخاص بـ {0} في المتصفح. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | تم فتح رابط التحديث الخاص بـ {0} في المتصفح. |
| `Copy_LinkDone` | Copied the link of {0} | تم نسخ رابط {0} |
| `Appearance_IconSize` | Icon size | حجم الأيقونة |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | حجم أيقونة التطبيق في القائمة. تتبع القائمة الاختيار فورًا. |
| `IconSize_Small` | Small | صغير |
| `IconSize_Medium` | Medium | متوسط |
| `IconSize_Large` | Large | كبير |

## cs (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Odkaz na podporu |
| `Column_UpdateLink` | Update link | Odkaz na aktualizaci |
| `Command_OpenSupportLink` | Open support link | Otevřít odkaz na podporu |
| `Command_CopySupportLink` | Copy support link | Kopírovat odkaz na podporu |
| `Command_OpenUpdateLink` | Open update link | Otevřít odkaz na aktualizaci |
| `Command_CopyUpdateLink` | Copy update link | Kopírovat odkaz na aktualizaci |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Odkaz na podporu aplikace {0} byl otevřen v prohlížeči. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Odkaz na aktualizaci aplikace {0} byl otevřen v prohlížeči. |
| `Copy_LinkDone` | Copied the link of {0} | Odkaz aplikace {0} byl zkopírován |
| `Appearance_IconSize` | Icon size | Velikost ikon |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Velikost ikony aplikace v seznamu. Seznam se řídí volbou okamžitě. |
| `IconSize_Small` | Small | Malé |
| `IconSize_Medium` | Medium | Střední |
| `IconSize_Large` | Large | Velké |

## de (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Support-Link |
| `Column_UpdateLink` | Update link | Update-Link |
| `Command_OpenSupportLink` | Open support link | Support-Link öffnen |
| `Command_CopySupportLink` | Copy support link | Support-Link kopieren |
| `Command_OpenUpdateLink` | Open update link | Update-Link öffnen |
| `Command_CopyUpdateLink` | Copy update link | Update-Link kopieren |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Der Support-Link von {0} wurde im Browser geöffnet. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Der Update-Link von {0} wurde im Browser geöffnet. |
| `Copy_LinkDone` | Copied the link of {0} | Link von {0} kopiert |
| `Appearance_IconSize` | Icon size | Symbolgröße |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Die Größe des Anwendungssymbols in der Liste. Die Liste folgt der Auswahl sofort. |
| `IconSize_Small` | Small | Klein |
| `IconSize_Medium` | Medium | Mittel |
| `IconSize_Large` | Large | Groß |

## el (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Σύνδεσμος υποστήριξης |
| `Column_UpdateLink` | Update link | Σύνδεσμος ενημέρωσης |
| `Command_OpenSupportLink` | Open support link | Άνοιγμα συνδέσμου υποστήριξης |
| `Command_CopySupportLink` | Copy support link | Αντιγραφή συνδέσμου υποστήριξης |
| `Command_OpenUpdateLink` | Open update link | Άνοιγμα συνδέσμου ενημέρωσης |
| `Command_CopyUpdateLink` | Copy update link | Αντιγραφή συνδέσμου ενημέρωσης |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Ο σύνδεσμος υποστήριξης του {0} άνοιξε στο πρόγραμμα περιήγησης. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Ο σύνδεσμος ενημέρωσης του {0} άνοιξε στο πρόγραμμα περιήγησης. |
| `Copy_LinkDone` | Copied the link of {0} | Ο σύνδεσμος του {0} αντιγράφηκε |
| `Appearance_IconSize` | Icon size | Μέγεθος εικονιδίου |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Το μέγεθος του εικονιδίου της εφαρμογής στη λίστα. Η λίστα ακολουθεί την επιλογή αμέσως. |
| `IconSize_Small` | Small | Μικρό |
| `IconSize_Medium` | Medium | Μεσαίο |
| `IconSize_Large` | Large | Μεγάλο |

## es (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Enlace de soporte |
| `Column_UpdateLink` | Update link | Enlace de actualización |
| `Command_OpenSupportLink` | Open support link | Abrir enlace de soporte |
| `Command_CopySupportLink` | Copy support link | Copiar enlace de soporte |
| `Command_OpenUpdateLink` | Open update link | Abrir enlace de actualización |
| `Command_CopyUpdateLink` | Copy update link | Copiar enlace de actualización |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | El enlace de soporte de {0} se abrió en el navegador. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | El enlace de actualización de {0} se abrió en el navegador. |
| `Copy_LinkDone` | Copied the link of {0} | Se copió el enlace de {0} |
| `Appearance_IconSize` | Icon size | Tamaño de icono |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | El tamaño del icono de la aplicación en la lista. La lista sigue la elección de inmediato. |
| `IconSize_Small` | Small | Pequeño |
| `IconSize_Medium` | Medium | Mediano |
| `IconSize_Large` | Large | Grande |

## fr (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Lien d'assistance |
| `Column_UpdateLink` | Update link | Lien de mise à jour |
| `Command_OpenSupportLink` | Open support link | Ouvrir le lien d'assistance |
| `Command_CopySupportLink` | Copy support link | Copier le lien d'assistance |
| `Command_OpenUpdateLink` | Open update link | Ouvrir le lien de mise à jour |
| `Command_CopyUpdateLink` | Copy update link | Copier le lien de mise à jour |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Le lien d'assistance de {0} a été ouvert dans le navigateur. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Le lien de mise à jour de {0} a été ouvert dans le navigateur. |
| `Copy_LinkDone` | Copied the link of {0} | Lien de {0} copié |
| `Appearance_IconSize` | Icon size | Taille des icônes |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Taille de l'icône de l'application dans la liste. La liste suit le choix immédiatement. |
| `IconSize_Small` | Small | Petite |
| `IconSize_Medium` | Medium | Moyenne |
| `IconSize_Large` | Large | Grande |

## hu (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Támogatási hivatkozás |
| `Column_UpdateLink` | Update link | Frissítési hivatkozás |
| `Command_OpenSupportLink` | Open support link | Támogatási hivatkozás megnyitása |
| `Command_CopySupportLink` | Copy support link | Támogatási hivatkozás másolása |
| `Command_OpenUpdateLink` | Open update link | Frissítési hivatkozás megnyitása |
| `Command_CopyUpdateLink` | Copy update link | Frissítési hivatkozás másolása |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | A(z) {0} támogatási hivatkozása megnyílt a böngészőben. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | A(z) {0} frissítési hivatkozása megnyílt a böngészőben. |
| `Copy_LinkDone` | Copied the link of {0} | A(z) {0} hivatkozása átmásolva |
| `Appearance_IconSize` | Icon size | Ikonméret |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Az alkalmazás ikonjának mérete a listában. A lista azonnal követi a választást. |
| `IconSize_Small` | Small | Kicsi |
| `IconSize_Medium` | Medium | Közepes |
| `IconSize_Large` | Large | Nagy |

## id (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Tautan dukungan |
| `Column_UpdateLink` | Update link | Tautan pembaruan |
| `Command_OpenSupportLink` | Open support link | Buka tautan dukungan |
| `Command_CopySupportLink` | Copy support link | Salin tautan dukungan |
| `Command_OpenUpdateLink` | Open update link | Buka tautan pembaruan |
| `Command_CopyUpdateLink` | Copy update link | Salin tautan pembaruan |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Tautan dukungan {0} dibuka di peramban. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Tautan pembaruan {0} dibuka di peramban. |
| `Copy_LinkDone` | Copied the link of {0} | Tautan {0} disalin |
| `Appearance_IconSize` | Icon size | Ukuran ikon |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Ukuran ikon aplikasi dalam daftar. Daftar langsung mengikuti pilihan. |
| `IconSize_Small` | Small | Kecil |
| `IconSize_Medium` | Medium | Sedang |
| `IconSize_Large` | Large | Besar |

## it (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Link di supporto |
| `Column_UpdateLink` | Update link | Link di aggiornamento |
| `Command_OpenSupportLink` | Open support link | Apri link di supporto |
| `Command_CopySupportLink` | Copy support link | Copia link di supporto |
| `Command_OpenUpdateLink` | Open update link | Apri link di aggiornamento |
| `Command_CopyUpdateLink` | Copy update link | Copia link di aggiornamento |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Il link di supporto di {0} è stato aperto nel browser. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Il link di aggiornamento di {0} è stato aperto nel browser. |
| `Copy_LinkDone` | Copied the link of {0} | Link di {0} copiato |
| `Appearance_IconSize` | Icon size | Dimensione icone |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | La dimensione dell'icona dell'applicazione nell'elenco. L'elenco segue subito la scelta. |
| `IconSize_Small` | Small | Piccola |
| `IconSize_Medium` | Medium | Media |
| `IconSize_Large` | Large | Grande |

## ja (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | サポートリンク |
| `Column_UpdateLink` | Update link | 更新リンク |
| `Command_OpenSupportLink` | Open support link | サポートリンクを開く |
| `Command_CopySupportLink` | Copy support link | サポートリンクをコピー |
| `Command_OpenUpdateLink` | Open update link | 更新リンクを開く |
| `Command_CopyUpdateLink` | Copy update link | 更新リンクをコピー |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | {0} のサポートリンクをブラウザーで開きました。 |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | {0} の更新リンクをブラウザーで開きました。 |
| `Copy_LinkDone` | Copied the link of {0} | {0} のリンクをコピーしました |
| `Appearance_IconSize` | Icon size | アイコンのサイズ |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 一覧に表示するアプリケーションのアイコンのサイズです。選択はすぐに一覧に反映されます。 |
| `IconSize_Small` | Small | 小 |
| `IconSize_Medium` | Medium | 中 |
| `IconSize_Large` | Large | 大 |

## ko (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | 지원 링크 |
| `Column_UpdateLink` | Update link | 업데이트 링크 |
| `Command_OpenSupportLink` | Open support link | 지원 링크 열기 |
| `Command_CopySupportLink` | Copy support link | 지원 링크 복사 |
| `Command_OpenUpdateLink` | Open update link | 업데이트 링크 열기 |
| `Command_CopyUpdateLink` | Copy update link | 업데이트 링크 복사 |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | {0}의 지원 링크를 브라우저에서 열었습니다. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | {0}의 업데이트 링크를 브라우저에서 열었습니다. |
| `Copy_LinkDone` | Copied the link of {0} | {0}의 링크를 복사했습니다 |
| `Appearance_IconSize` | Icon size | 아이콘 크기 |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 목록에 표시되는 응용 프로그램 아이콘의 크기입니다. 선택하면 목록에 바로 반영됩니다. |
| `IconSize_Small` | Small | 작게 |
| `IconSize_Medium` | Medium | 보통 |
| `IconSize_Large` | Large | 크게 |

## nl (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Ondersteuningslink |
| `Column_UpdateLink` | Update link | Updatelink |
| `Command_OpenSupportLink` | Open support link | Ondersteuningslink openen |
| `Command_CopySupportLink` | Copy support link | Ondersteuningslink kopiëren |
| `Command_OpenUpdateLink` | Open update link | Updatelink openen |
| `Command_CopyUpdateLink` | Copy update link | Updatelink kopiëren |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | De ondersteuningslink van {0} is geopend in de browser. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | De updatelink van {0} is geopend in de browser. |
| `Copy_LinkDone` | Copied the link of {0} | Link van {0} gekopieerd |
| `Appearance_IconSize` | Icon size | Pictogramgrootte |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | De grootte van het toepassingspictogram in de lijst. De lijst volgt de keuze direct. |
| `IconSize_Small` | Small | Klein |
| `IconSize_Medium` | Medium | Gemiddeld |
| `IconSize_Large` | Large | Groot |

## pl (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Link do pomocy technicznej |
| `Column_UpdateLink` | Update link | Link do aktualizacji |
| `Command_OpenSupportLink` | Open support link | Otwórz link do pomocy technicznej |
| `Command_CopySupportLink` | Copy support link | Kopiuj link do pomocy technicznej |
| `Command_OpenUpdateLink` | Open update link | Otwórz link do aktualizacji |
| `Command_CopyUpdateLink` | Copy update link | Kopiuj link do aktualizacji |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Link do pomocy technicznej aplikacji {0} został otwarty w przeglądarce. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Link do aktualizacji aplikacji {0} został otwarty w przeglądarce. |
| `Copy_LinkDone` | Copied the link of {0} | Skopiowano link aplikacji {0} |
| `Appearance_IconSize` | Icon size | Rozmiar ikon |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Rozmiar ikony aplikacji na liście. Lista od razu stosuje wybór. |
| `IconSize_Small` | Small | Mały |
| `IconSize_Medium` | Medium | Średni |
| `IconSize_Large` | Large | Duży |

## pt-BR (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Link de suporte |
| `Column_UpdateLink` | Update link | Link de atualização |
| `Command_OpenSupportLink` | Open support link | Abrir link de suporte |
| `Command_CopySupportLink` | Copy support link | Copiar link de suporte |
| `Command_OpenUpdateLink` | Open update link | Abrir link de atualização |
| `Command_CopyUpdateLink` | Copy update link | Copiar link de atualização |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | O link de suporte de {0} foi aberto no navegador. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | O link de atualização de {0} foi aberto no navegador. |
| `Copy_LinkDone` | Copied the link of {0} | Link de {0} copiado |
| `Appearance_IconSize` | Icon size | Tamanho do ícone |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | O tamanho do ícone do aplicativo na lista. A lista segue a escolha imediatamente. |
| `IconSize_Small` | Small | Pequeno |
| `IconSize_Medium` | Medium | Médio |
| `IconSize_Large` | Large | Grande |

## pt (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Ligação de suporte |
| `Column_UpdateLink` | Update link | Ligação de atualização |
| `Command_OpenSupportLink` | Open support link | Abrir ligação de suporte |
| `Command_CopySupportLink` | Copy support link | Copiar ligação de suporte |
| `Command_OpenUpdateLink` | Open update link | Abrir ligação de atualização |
| `Command_CopyUpdateLink` | Copy update link | Copiar ligação de atualização |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | A ligação de suporte de {0} foi aberta no navegador. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | A ligação de atualização de {0} foi aberta no navegador. |
| `Copy_LinkDone` | Copied the link of {0} | Ligação de {0} copiada |
| `Appearance_IconSize` | Icon size | Tamanho do ícone |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | O tamanho do ícone da aplicação na lista. A lista segue a escolha imediatamente. |
| `IconSize_Small` | Small | Pequeno |
| `IconSize_Medium` | Medium | Médio |
| `IconSize_Large` | Large | Grande |

## ru (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Ссылка на поддержку |
| `Column_UpdateLink` | Update link | Ссылка на обновление |
| `Command_OpenSupportLink` | Open support link | Открыть ссылку на поддержку |
| `Command_CopySupportLink` | Copy support link | Копировать ссылку на поддержку |
| `Command_OpenUpdateLink` | Open update link | Открыть ссылку на обновление |
| `Command_CopyUpdateLink` | Copy update link | Копировать ссылку на обновление |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Ссылка на поддержку для {0} открыта в браузере. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Ссылка на обновление для {0} открыта в браузере. |
| `Copy_LinkDone` | Copied the link of {0} | Ссылка для {0} скопирована |
| `Appearance_IconSize` | Icon size | Размер значков |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Размер значка приложения в списке. Список сразу применяет выбор. |
| `IconSize_Small` | Small | Маленький |
| `IconSize_Medium` | Medium | Средний |
| `IconSize_Large` | Large | Большой |

## sl (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Povezava do podpore |
| `Column_UpdateLink` | Update link | Povezava do posodobitve |
| `Command_OpenSupportLink` | Open support link | Odpri povezavo do podpore |
| `Command_CopySupportLink` | Copy support link | Kopiraj povezavo do podpore |
| `Command_OpenUpdateLink` | Open update link | Odpri povezavo do posodobitve |
| `Command_CopyUpdateLink` | Copy update link | Kopiraj povezavo do posodobitve |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Povezava do podpore za {0} je odprta v brskalniku. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Povezava do posodobitve za {0} je odprta v brskalniku. |
| `Copy_LinkDone` | Copied the link of {0} | Povezava za {0} je kopirana |
| `Appearance_IconSize` | Icon size | Velikost ikon |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Velikost ikone programa na seznamu. Seznam takoj sledi izbiri. |
| `IconSize_Small` | Small | Majhna |
| `IconSize_Medium` | Medium | Srednja |
| `IconSize_Large` | Large | Velika |

## sv (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Supportlänk |
| `Column_UpdateLink` | Update link | Uppdateringslänk |
| `Command_OpenSupportLink` | Open support link | Öppna supportlänk |
| `Command_CopySupportLink` | Copy support link | Kopiera supportlänk |
| `Command_OpenUpdateLink` | Open update link | Öppna uppdateringslänk |
| `Command_CopyUpdateLink` | Copy update link | Kopiera uppdateringslänk |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Supportlänken för {0} öppnades i webbläsaren. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Uppdateringslänken för {0} öppnades i webbläsaren. |
| `Copy_LinkDone` | Copied the link of {0} | Länken för {0} kopierades |
| `Appearance_IconSize` | Icon size | Ikonstorlek |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Storleken på programikonen i listan. Listan följer valet direkt. |
| `IconSize_Small` | Small | Liten |
| `IconSize_Medium` | Medium | Medel |
| `IconSize_Large` | Large | Stor |

## tr (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Destek bağlantısı |
| `Column_UpdateLink` | Update link | Güncelleme bağlantısı |
| `Command_OpenSupportLink` | Open support link | Destek bağlantısını aç |
| `Command_CopySupportLink` | Copy support link | Destek bağlantısını kopyala |
| `Command_OpenUpdateLink` | Open update link | Güncelleme bağlantısını aç |
| `Command_CopyUpdateLink` | Copy update link | Güncelleme bağlantısını kopyala |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | {0} uygulamasının destek bağlantısı tarayıcıda açıldı. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | {0} uygulamasının güncelleme bağlantısı tarayıcıda açıldı. |
| `Copy_LinkDone` | Copied the link of {0} | {0} uygulamasının bağlantısı kopyalandı |
| `Appearance_IconSize` | Icon size | Simge boyutu |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Listedeki uygulama simgesinin boyutu. Liste seçimi hemen uygular. |
| `IconSize_Small` | Small | Küçük |
| `IconSize_Medium` | Medium | Orta |
| `IconSize_Large` | Large | Büyük |

## uk (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Посилання на підтримку |
| `Column_UpdateLink` | Update link | Посилання на оновлення |
| `Command_OpenSupportLink` | Open support link | Відкрити посилання на підтримку |
| `Command_CopySupportLink` | Copy support link | Копіювати посилання на підтримку |
| `Command_OpenUpdateLink` | Open update link | Відкрити посилання на оновлення |
| `Command_CopyUpdateLink` | Copy update link | Копіювати посилання на оновлення |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Посилання на підтримку для {0} відкрито в браузері. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Посилання на оновлення для {0} відкрито в браузері. |
| `Copy_LinkDone` | Copied the link of {0} | Посилання для {0} скопійовано |
| `Appearance_IconSize` | Icon size | Розмір значків |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Розмір значка програми в списку. Список одразу застосовує вибір. |
| `IconSize_Small` | Small | Малий |
| `IconSize_Medium` | Medium | Середній |
| `IconSize_Large` | Large | Великий |

## vi (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | Liên kết hỗ trợ |
| `Column_UpdateLink` | Update link | Liên kết cập nhật |
| `Command_OpenSupportLink` | Open support link | Mở liên kết hỗ trợ |
| `Command_CopySupportLink` | Copy support link | Sao chép liên kết hỗ trợ |
| `Command_OpenUpdateLink` | Open update link | Mở liên kết cập nhật |
| `Command_CopyUpdateLink` | Copy update link | Sao chép liên kết cập nhật |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | Đã mở liên kết hỗ trợ của {0} trong trình duyệt. |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | Đã mở liên kết cập nhật của {0} trong trình duyệt. |
| `Copy_LinkDone` | Copied the link of {0} | Đã sao chép liên kết của {0} |
| `Appearance_IconSize` | Icon size | Kích thước biểu tượng |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | Kích thước biểu tượng ứng dụng trong danh sách. Danh sách làm theo lựa chọn ngay. |
| `IconSize_Small` | Small | Nhỏ |
| `IconSize_Medium` | Medium | Vừa |
| `IconSize_Large` | Large | Lớn |

## zh-Hans (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | 支持链接 |
| `Column_UpdateLink` | Update link | 更新链接 |
| `Command_OpenSupportLink` | Open support link | 打开支持链接 |
| `Command_CopySupportLink` | Copy support link | 复制支持链接 |
| `Command_OpenUpdateLink` | Open update link | 打开更新链接 |
| `Command_CopyUpdateLink` | Copy update link | 复制更新链接 |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | 已在浏览器中打开 {0} 的支持链接。 |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | 已在浏览器中打开 {0} 的更新链接。 |
| `Copy_LinkDone` | Copied the link of {0} | 已复制 {0} 的链接 |
| `Appearance_IconSize` | Icon size | 图标大小 |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 列表中应用程序图标的大小。列表会立即按所选大小显示。 |
| `IconSize_Small` | Small | 小 |
| `IconSize_Medium` | Medium | 中 |
| `IconSize_Large` | Large | 大 |

## zh-Hant (icon size and links)

| Key | English | Current text |
|---|---|---|
| `Column_SupportLink` | Support link | 支援連結 |
| `Column_UpdateLink` | Update link | 更新連結 |
| `Command_OpenSupportLink` | Open support link | 開啟支援連結 |
| `Command_CopySupportLink` | Copy support link | 複製支援連結 |
| `Command_OpenUpdateLink` | Open update link | 開啟更新連結 |
| `Command_CopyUpdateLink` | Copy update link | 複製更新連結 |
| `Open_SupportLinkDone` | The support link of {0} was opened in the browser. | 已在瀏覽器中開啟 {0} 的支援連結。 |
| `Open_UpdateLinkDone` | The update link of {0} was opened in the browser. | 已在瀏覽器中開啟 {0} 的更新連結。 |
| `Copy_LinkDone` | Copied the link of {0} | 已複製 {0} 的連結 |
| `Appearance_IconSize` | Icon size | 圖示大小 |
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 清單中應用程式圖示的大小。清單會立即依所選大小顯示。 |
| `IconSize_Small` | Small | 小 |
| `IconSize_Medium` | Medium | 中 |
| `IconSize_Large` | Large | 大 |

# Text size and last used column: 15 more texts per language

These 15 texts belong to the text size setting of the settings pane (the label with its tooltip and the three sizes), to the optional column "Last used (estimated)" of the list (the column name, its tooltip, the tooltip of a cell, the three source names, the text for an application that was not checked, and the text for no date), and to two status texts of the scan. Check them in the same way as the texts above. The words "estimated" and "estimate" must stay in the column name and the tooltips: the date is never a fact, and the tooltip must say that it can be wrong or missing. A size name must be one short word, because the combo box shows it as its value. The tooltip of a cell has two values: {0} is the date and {1} is the source. The texts are machine translations.

## ar (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | حجم النص |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | حجم النص في النافذة. تكبر الصفوف وعناصر التحكم بالقدر الذي يحتاجه النص فقط. تتبع النافذة الاختيار فورًا. |
| `TextSize_Standard` | Standard | قياسي |
| `TextSize_Larger` | Larger | أكبر |
| `TextSize_Largest` | Largest | الأكبر |
| `Column_LastUsed` | Last used (estimated) | آخر استخدام (تقديري) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | هذا تقدير. يأتي التاريخ من أفضل مصدر يحتوي على تاريخ: قائمة UserAssist للمستخدم الحالي أو مجلد Prefetch. تُحتسب فقط البرامج التي بدأها المستخدم الحالي من واجهة Windows. لا تُحتسب عمليات البدء بواسطة مستخدمين آخرين أو الخدمات أو من سطر الأوامر. قد يكون غير صحيح أو مفقودًا. الخلية الفارغة تعني أنه لا يوجد تاريخ في أي مصدر. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | آخر استخدام تقديري: {0}. المصدر: {1}. تُحتسب فقط عمليات البدء من واجهة Windows بواسطة المستخدم الحالي، وليس بواسطة مستخدمين آخرين أو الخدمات أو من سطر الأوامر. هذا تقدير وقد يكون غير صحيح أو مفقودًا. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist للمستخدم الحالي، مطابقة حسب مسار ملف البرنامج |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist للمستخدم الحالي، مطابقة حسب اسم الملف فقط |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | مجلد Prefetch، مطابقة حسب اسم الملف |
| `LastUsed_NotChecked` | Not checked: time limit reached | لم يتم الفحص: تم بلوغ حد الوقت |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | لا يوجد تاريخ. لا يوجد مصدر على هذا الكمبيوتر يذكر متى استُخدم التطبيق آخر مرة. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | جارٍ تقدير آخر استخدام للتطبيقات |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | لم يتم فحص آخر استخدام لـ {0} تطبيقًا: تم بلوغ حد الوقت |

## cs (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Velikost textu |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Velikost textu v okně. Řádky a ovládací prvky rostou jen tak, jak text potřebuje. Okno se řídí výběrem okamžitě. |
| `TextSize_Standard` | Standard | Standardní |
| `TextSize_Larger` | Larger | Větší |
| `TextSize_Largest` | Largest | Největší |
| `Column_LastUsed` | Last used (estimated) | Naposledy použito (odhad) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Odhad. Datum pochází z nejlepšího zdroje, který nějaké má: ze seznamu UserAssist aktuálního uživatele nebo ze složky Prefetch. Počítají se jen programy, které aktuální uživatel spustil z prostředí Windows. Spuštění jinými uživateli, službami nebo z příkazového řádku se nepočítají. Může být nesprávný nebo chybět. Prázdná buňka znamená, že žádný zdroj nemá datum. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Odhadované poslední použití: {0}. Zdroj: {1}. Počítají se jen spuštění z prostředí aktuálním uživatelem, ne spuštění jinými uživateli, službami nebo z příkazového řádku. Je to odhad a může být nesprávný nebo chybět. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist aktuálního uživatele, přiřazeno podle cesty k souboru programu |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist aktuálního uživatele, přiřazeno pouze podle názvu souboru |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | složka Prefetch, přiřazeno podle názvu souboru |
| `LastUsed_NotChecked` | Not checked: time limit reached | Nezkontrolováno: dosaženo časového limitu |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Žádné datum. Žádný zdroj v tomto počítači neuvádí, kdy byla aplikace naposledy použita. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Odhad posledního použití aplikací |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Poslední použití nebylo zkontrolováno u {0} aplikací: dosaženo časového limitu |

## de (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Textgröße |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Die Größe des Textes im Fenster. Zeilen und Steuerelemente wachsen nur so weit, wie der Text es braucht. Das Fenster folgt der Auswahl sofort. |
| `TextSize_Standard` | Standard | Standard |
| `TextSize_Larger` | Larger | Größer |
| `TextSize_Largest` | Largest | Am größten |
| `Column_LastUsed` | Last used (estimated) | Zuletzt verwendet (geschätzt) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Eine Schätzung. Das Datum stammt aus der besten Quelle, die eines hat: der UserAssist-Liste des aktuellen Benutzers oder dem Prefetch-Ordner. Es zählen nur Programme, die der aktuelle Benutzer über die Windows-Shell gestartet hat. Starts durch andere Benutzer, durch Dienste oder über die Befehlszeile werden nicht gezählt. Es kann falsch sein oder fehlen. Eine leere Zelle bedeutet, dass keine Quelle ein Datum hat. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Geschätzte letzte Verwendung: {0}. Quelle: {1}. Es zählen nur Starts über die Shell durch den aktuellen Benutzer, nicht Starts durch andere Benutzer, durch Dienste oder über die Befehlszeile. Dies ist eine Schätzung und kann falsch sein oder fehlen. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist des aktuellen Benutzers, zugeordnet über den Pfad der Programmdatei |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist des aktuellen Benutzers, nur über den Dateinamen zugeordnet |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch-Ordner, zugeordnet über den Dateinamen |
| `LastUsed_NotChecked` | Not checked: time limit reached | Nicht geprüft: Zeitlimit erreicht |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Kein Datum. Keine Quelle auf diesem Computer gibt an, wann die Anwendung zuletzt verwendet wurde. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Die letzte Verwendung der Anwendungen wird geschätzt |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Die letzte Verwendung wurde für {0} Anwendungen nicht geprüft: Zeitlimit erreicht |

## el (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Μέγεθος κειμένου |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Το μέγεθος του κειμένου στο παράθυρο. Οι γραμμές και τα στοιχεία ελέγχου μεγαλώνουν μόνο όσο χρειάζεται το κείμενο. Το παράθυρο ακολουθεί την επιλογή αμέσως. |
| `TextSize_Standard` | Standard | Τυπικό |
| `TextSize_Larger` | Larger | Μεγαλύτερο |
| `TextSize_Largest` | Largest | Μέγιστο |
| `Column_LastUsed` | Last used (estimated) | Τελευταία χρήση (εκτίμηση) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Εκτίμηση. Η ημερομηνία προέρχεται από την καλύτερη πηγή που έχει μία: τη λίστα UserAssist του τρέχοντος χρήστη ή τον φάκελο Prefetch. Μετρούν μόνο τα προγράμματα που ο τρέχων χρήστης ξεκίνησε από το κέλυφος των Windows. Οι εκκινήσεις από άλλους χρήστες, από υπηρεσίες ή από τη γραμμή εντολών δεν μετρούν. Μπορεί να είναι λανθασμένη ή να λείπει. Ένα κενό κελί σημαίνει ότι καμία πηγή δεν έχει ημερομηνία. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Εκτιμώμενη τελευταία χρήση: {0}. Πηγή: {1}. Μετρούν μόνο οι εκκινήσεις από το κέλυφος από τον τρέχοντα χρήστη, όχι οι εκκινήσεις από άλλους χρήστες, από υπηρεσίες ή από τη γραμμή εντολών. Πρόκειται για εκτίμηση και μπορεί να είναι λανθασμένη ή να λείπει. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist του τρέχοντος χρήστη, αντιστοίχιση με τη διαδρομή του αρχείου του προγράμματος |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist του τρέχοντος χρήστη, αντιστοίχιση μόνο με το όνομα αρχείου |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | φάκελος Prefetch, αντιστοίχιση με το όνομα αρχείου |
| `LastUsed_NotChecked` | Not checked: time limit reached | Δεν ελέγχθηκε: συμπληρώθηκε το χρονικό όριο |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Καμία ημερομηνία. Καμία πηγή σε αυτόν τον υπολογιστή δεν δείχνει πότε χρησιμοποιήθηκε τελευταία φορά η εφαρμογή. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Εκτίμηση της τελευταίας χρήσης των εφαρμογών |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Η τελευταία χρήση δεν ελέγχθηκε για {0} εφαρμογές: συμπληρώθηκε το χρονικό όριο |

## es (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Tamaño del texto |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | El tamaño del texto de la ventana. Las filas y los controles solo crecen lo que el texto necesita. La ventana sigue la elección al instante. |
| `TextSize_Standard` | Standard | Estándar |
| `TextSize_Larger` | Larger | Más grande |
| `TextSize_Largest` | Largest | El más grande |
| `Column_LastUsed` | Last used (estimated) | Último uso (estimado) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Una estimación. La fecha procede de la mejor fuente que tenga una: la lista UserAssist del usuario actual o la carpeta Prefetch. Solo cuentan los programas que el usuario actual inició desde el shell de Windows. No se cuentan los inicios por otros usuarios, por servicios ni desde la línea de comandos. Puede ser incorrecta o faltar. Una celda vacía significa que ninguna fuente tiene una fecha. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Último uso estimado: {0}. Origen: {1}. Solo cuentan los inicios desde el shell por el usuario actual, no los inicios por otros usuarios, por servicios ni desde la línea de comandos. Es una estimación y puede ser incorrecta o faltar. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist del usuario actual, asociado por la ruta del archivo del programa |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist del usuario actual, asociado solo por el nombre de archivo |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | carpeta Prefetch, asociada por el nombre de archivo |
| `LastUsed_NotChecked` | Not checked: time limit reached | No comprobado: se alcanzó el límite de tiempo |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Sin fecha. Ninguna fuente de este equipo indica cuándo se usó por última vez la aplicación. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Estimando cuándo se usaron por última vez las aplicaciones |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | No se comprobó el último uso de {0} aplicaciones: se alcanzó el límite de tiempo |

## fr (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Taille du texte |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Taille du texte dans la fenêtre. Les lignes et les contrôles ne grandissent que selon les besoins du texte. La fenêtre suit le choix immédiatement. |
| `TextSize_Standard` | Standard | Standard |
| `TextSize_Larger` | Larger | Plus grand |
| `TextSize_Largest` | Largest | Le plus grand |
| `Column_LastUsed` | Last used (estimated) | Dernière utilisation (estimée) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Une estimation. La date provient de la meilleure source qui en a une : la liste UserAssist de l’utilisateur actuel ou le dossier Prefetch. Seuls comptent les programmes que l’utilisateur actuel a lancés depuis le shell Windows. Les lancements par d’autres utilisateurs, par des services ou en ligne de commande ne sont pas comptés. Elle peut être fausse ou absente. Une cellule vide signifie qu’aucune source n’a de date. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Dernière utilisation estimée : {0}. Source : {1}. Seuls comptent les lancements depuis le shell par l’utilisateur actuel, pas ceux par d’autres utilisateurs, par des services ou en ligne de commande. Il s’agit d’une estimation, qui peut être fausse ou absente. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist de l'utilisateur actuel, associé par le chemin du fichier du programme |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist de l'utilisateur actuel, associé par le nom de fichier seulement |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | dossier Prefetch, associé par le nom de fichier |
| `LastUsed_NotChecked` | Not checked: time limit reached | Non vérifié : limite de temps atteinte |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Aucune date. Aucune source de cet ordinateur n'indique quand l'application a été utilisée pour la dernière fois. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Estimation de la dernière utilisation des applications |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Dernière utilisation non vérifiée pour {0} applications : limite de temps atteinte |

## hu (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Szövegméret |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Az ablakban lévő szöveg mérete. A sorok és a vezérlők csak annyit nőnek, amennyit a szöveg igényel. Az ablak azonnal követi a választást. |
| `TextSize_Standard` | Standard | Normál |
| `TextSize_Larger` | Larger | Nagyobb |
| `TextSize_Largest` | Largest | Legnagyobb |
| `Column_LastUsed` | Last used (estimated) | Utoljára használva (becsült) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Becslés. A dátum a legjobb olyan forrásból származik, amely rendelkezik vele: az aktuális felhasználó UserAssist-listájából vagy a Prefetch mappából. Csak azok a programok számítanak, amelyeket az aktuális felhasználó a Windows shellből indított. Más felhasználók, szolgáltatások vagy a parancssor általi indítások nem számítanak. Lehet hibás vagy hiányozhat. Az üres cella azt jelenti, hogy egyik forrásnak sincs dátuma. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Becsült utolsó használat: {0}. Forrás: {1}. Csak az aktuális felhasználó shellből történő indításai számítanak, a más felhasználók, szolgáltatások vagy a parancssor általi indítások nem. Ez egy becslés, és lehet hibás vagy hiányozhat. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | Az aktuális felhasználó UserAssist listája, a programfájl útvonala alapján egyeztetve |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | Az aktuális felhasználó UserAssist listája, csak a fájlnév alapján egyeztetve |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch mappa, a fájlnév alapján egyeztetve |
| `LastUsed_NotChecked` | Not checked: time limit reached | Nincs ellenőrizve: az időkorlát elérve |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Nincs dátum. A számítógépen egyik forrás sem mondja meg, mikor használták utoljára az alkalmazást. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Az alkalmazások utolsó használatának becslése |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Az utolsó használatot {0} alkalmazásnál nem ellenőrizte: az időkorlát elérve |

## id (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Ukuran teks |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Ukuran teks di jendela. Baris dan kontrol hanya membesar sesuai kebutuhan teks. Jendela mengikuti pilihan saat itu juga. |
| `TextSize_Standard` | Standard | Standar |
| `TextSize_Larger` | Larger | Lebih besar |
| `TextSize_Largest` | Largest | Terbesar |
| `Column_LastUsed` | Last used (estimated) | Terakhir digunakan (perkiraan) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Perkiraan. Tanggal berasal dari sumber terbaik yang memilikinya: daftar UserAssist milik pengguna saat ini atau folder Prefetch. Hanya program yang dijalankan pengguna saat ini dari shell Windows yang dihitung. Peluncuran oleh pengguna lain, oleh layanan, atau dari baris perintah tidak dihitung. Tanggal bisa salah atau tidak ada. Sel kosong berarti tidak ada sumber yang memiliki tanggal. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Perkiraan penggunaan terakhir: {0}. Sumber: {1}. Hanya peluncuran dari shell oleh pengguna saat ini yang dihitung, bukan peluncuran oleh pengguna lain, oleh layanan, atau dari baris perintah. Ini adalah perkiraan dan bisa salah atau tidak ada. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist pengguna saat ini, dicocokkan dengan jalur file program |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist pengguna saat ini, dicocokkan hanya dengan nama file |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | folder Prefetch, dicocokkan dengan nama file |
| `LastUsed_NotChecked` | Not checked: time limit reached | Tidak diperiksa: batas waktu tercapai |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Tidak ada tanggal. Tidak ada sumber di komputer ini yang menyatakan kapan aplikasi terakhir digunakan. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Memperkirakan kapan aplikasi terakhir digunakan |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Penggunaan terakhir tidak diperiksa untuk {0} aplikasi: batas waktu tercapai |

## it (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Dimensione del testo |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | La dimensione del testo nella finestra. Le righe e i controlli crescono solo quanto serve al testo. La finestra segue subito la scelta. |
| `TextSize_Standard` | Standard | Standard |
| `TextSize_Larger` | Larger | Più grande |
| `TextSize_Largest` | Largest | Massima |
| `Column_LastUsed` | Last used (estimated) | Ultimo utilizzo (stimato) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Una stima. La data proviene dalla migliore fonte che ne ha una: l’elenco UserAssist dell’utente corrente o la cartella Prefetch. Contano solo i programmi avviati dall’utente corrente dalla shell di Windows. Gli avvii da parte di altri utenti, di servizi o dalla riga di comando non vengono contati. Può essere errata o mancare. Una cella vuota significa che nessuna fonte ha una data. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Ultimo utilizzo stimato: {0}. Fonte: {1}. Contano solo gli avvii dalla shell da parte dell’utente corrente, non quelli di altri utenti, di servizi o dalla riga di comando. Questa è una stima e può essere errata o mancare. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist dell'utente corrente, associato dal percorso del file del programma |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist dell'utente corrente, associato solo dal nome del file |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | cartella Prefetch, associata dal nome del file |
| `LastUsed_NotChecked` | Not checked: time limit reached | Non verificato: limite di tempo raggiunto |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Nessuna data. Nessuna fonte di questo computer indica quando l'applicazione è stata usata l'ultima volta. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Stima dell'ultimo utilizzo delle applicazioni |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Ultimo utilizzo non verificato per {0} applicazioni: limite di tempo raggiunto |

## ja (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | 文字サイズ |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | ウィンドウ内の文字の大きさです。行とコントロールは、文字に必要な分だけ大きくなります。選択はすぐにウィンドウに反映されます。 |
| `TextSize_Standard` | Standard | 標準 |
| `TextSize_Larger` | Larger | 大きめ |
| `TextSize_Largest` | Largest | 最大 |
| `Column_LastUsed` | Last used (estimated) | 最終使用日 (推定) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | 推定値です。日付は、日付を持つ最も適した情報源から取得します。現在のユーザーの UserAssist の一覧、または Prefetch フォルダーです。現在のユーザーが Windows シェルから起動したプログラムだけが対象です。他のユーザー、サービス、コマンド ラインからの起動は対象外です。誤っている場合や、取得できない場合があります。空のセルは、どの情報源にも日付がないことを示します。 |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | 推定の最終使用日: {0}。情報源: {1}。現在のユーザーによるシェルからの起動だけが対象で、他のユーザー、サービス、コマンド ラインからの起動は対象外です。これは推定値であり、誤っている場合や、取得できない場合があります。 |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | 現在のユーザーの UserAssist (プログラム ファイルのパスで照合) |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | 現在のユーザーの UserAssist (ファイル名のみで照合) |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch フォルダー (ファイル名で照合) |
| `LastUsed_NotChecked` | Not checked: time limit reached | 未確認: 制限時間に達しました |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | 日付なし。このコンピューターには、アプリケーションを最後に使用した日時を示す情報源がありません。 |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | アプリケーションの最終使用日を推定しています |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | {0} 件のアプリケーションの最終使用日は確認していません: 制限時間に達しました |

## ko (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | 텍스트 크기 |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | 창에 표시되는 텍스트의 크기입니다. 행과 컨트롤은 텍스트에 필요한 만큼만 커집니다. 선택은 즉시 창에 반영됩니다. |
| `TextSize_Standard` | Standard | 표준 |
| `TextSize_Larger` | Larger | 더 크게 |
| `TextSize_Largest` | Largest | 가장 크게 |
| `Column_LastUsed` | Last used (estimated) | 마지막 사용 (추정) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | 추정값입니다. 날짜는 날짜가 있는 가장 좋은 원본에서 가져옵니다. 현재 사용자의 UserAssist 목록 또는 Prefetch 폴더입니다. 현재 사용자가 Windows 셸에서 시작한 프로그램만 계산합니다. 다른 사용자, 서비스 또는 명령줄에서 시작한 경우는 계산하지 않습니다. 틀리거나 없을 수 있습니다. 빈 셀은 날짜가 있는 원본이 없음을 의미합니다. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | 추정 마지막 사용: {0}. 원본: {1}. 현재 사용자가 셸에서 시작한 경우만 계산하며, 다른 사용자, 서비스 또는 명령줄에서 시작한 경우는 계산하지 않습니다. 이 값은 추정값이며 틀리거나 없을 수 있습니다. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | 현재 사용자의 UserAssist, 프로그램 파일 경로로 일치 |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | 현재 사용자의 UserAssist, 파일 이름만으로 일치 |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch 폴더, 파일 이름으로 일치 |
| `LastUsed_NotChecked` | Not checked: time limit reached | 확인하지 않음: 시간 제한에 도달했습니다 |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | 날짜 없음. 이 컴퓨터의 어떤 원본도 응용 프로그램을 마지막으로 사용한 시점을 알려 주지 않습니다. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | 응용 프로그램의 마지막 사용 시점을 추정하는 중 |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | 응용 프로그램 {0}개의 마지막 사용을 확인하지 않았습니다: 시간 제한에 도달했습니다 |

## nl (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Tekstgrootte |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | De grootte van de tekst in het venster. Rijen en besturingselementen worden alleen zo groot als de tekst nodig heeft. Het venster volgt de keuze direct. |
| `TextSize_Standard` | Standard | Standaard |
| `TextSize_Larger` | Larger | Groter |
| `TextSize_Largest` | Largest | Grootst |
| `Column_LastUsed` | Last used (estimated) | Laatst gebruikt (geschat) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Een schatting. De datum komt uit de beste bron die er een heeft: de UserAssist-lijst van de huidige gebruiker of de map Prefetch. Alleen programma’s die de huidige gebruiker vanuit de Windows-shell heeft gestart, tellen mee. Starts door andere gebruikers, door services of vanaf de opdrachtregel tellen niet mee. De schatting kan onjuist zijn of ontbreken. Een lege cel betekent dat geen enkele bron een datum heeft. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Geschat laatste gebruik: {0}. Bron: {1}. Alleen starts vanuit de shell door de huidige gebruiker tellen mee, niet starts door andere gebruikers, door services of vanaf de opdrachtregel. Dit is een schatting en kan onjuist zijn of ontbreken. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist van de huidige gebruiker, gekoppeld via het pad van het programmabestand |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist van de huidige gebruiker, alleen gekoppeld via de bestandsnaam |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | map Prefetch, gekoppeld via de bestandsnaam |
| `LastUsed_NotChecked` | Not checked: time limit reached | Niet gecontroleerd: tijdslimiet bereikt |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Geen datum. Geen enkele bron op deze computer geeft aan wanneer de toepassing voor het laatst is gebruikt. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Het laatste gebruik van de toepassingen wordt geschat |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Laatste gebruik niet gecontroleerd voor {0} toepassingen: tijdslimiet bereikt |

## pl (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Rozmiar tekstu |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Rozmiar tekstu w oknie. Wiersze i kontrolki rosną tylko tyle, ile potrzebuje tekst. Okno od razu stosuje wybór. |
| `TextSize_Standard` | Standard | Standardowy |
| `TextSize_Larger` | Larger | Większy |
| `TextSize_Largest` | Largest | Największy |
| `Column_LastUsed` | Last used (estimated) | Ostatnie użycie (szacowane) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Szacunek. Data pochodzi z najlepszego źródła, które ją ma: listy UserAssist bieżącego użytkownika lub folderu Prefetch. Liczą się tylko programy uruchomione przez bieżącego użytkownika z powłoki systemu Windows. Uruchomienia przez innych użytkowników, przez usługi lub z wiersza polecenia nie są liczone. Może być błędna lub jej może brakować. Pusta komórka oznacza, że żadne źródło nie ma daty. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Szacowane ostatnie użycie: {0}. Źródło: {1}. Liczą się tylko uruchomienia z powłoki przez bieżącego użytkownika, a nie uruchomienia przez innych użytkowników, przez usługi lub z wiersza polecenia. To jest szacunek i może być błędny lub go może brakować. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist bieżącego użytkownika, dopasowane według ścieżki pliku programu |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist bieżącego użytkownika, dopasowane tylko według nazwy pliku |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | folder Prefetch, dopasowany według nazwy pliku |
| `LastUsed_NotChecked` | Not checked: time limit reached | Nie sprawdzono: osiągnięto limit czasu |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Brak daty. Żadne źródło na tym komputerze nie podaje, kiedy aplikacja była ostatnio używana. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Szacowanie ostatniego użycia aplikacji |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Nie sprawdzono ostatniego użycia dla {0} aplikacji: osiągnięto limit czasu |

## pt-BR (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Tamanho do texto |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | O tamanho do texto da janela. As linhas e os controles crescem apenas o quanto o texto precisa. A janela segue a escolha imediatamente. |
| `TextSize_Standard` | Standard | Padrão |
| `TextSize_Larger` | Larger | Maior |
| `TextSize_Largest` | Largest | Máximo |
| `Column_LastUsed` | Last used (estimated) | Último uso (estimado) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Uma estimativa. A data vem da melhor fonte que tiver uma: a lista UserAssist do usuário atual ou a pasta Prefetch. Contam apenas os programas que o usuário atual iniciou pelo shell do Windows. Inícios por outros usuários, por serviços ou pela linha de comando não são contados. Pode estar errada ou ausente. Uma célula vazia significa que nenhuma fonte tem uma data. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Último uso estimado: {0}. Fonte: {1}. Contam apenas os inícios pelo shell feitos pelo usuário atual, não os inícios por outros usuários, por serviços ou pela linha de comando. Isto é uma estimativa e pode estar errada ou ausente. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist do usuário atual, associado pelo caminho do arquivo do programa |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist do usuário atual, associado somente pelo nome do arquivo |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | pasta Prefetch, associada pelo nome do arquivo |
| `LastUsed_NotChecked` | Not checked: time limit reached | Não verificado: limite de tempo atingido |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Sem data. Nenhuma fonte deste computador informa quando o aplicativo foi usado pela última vez. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Estimando quando os aplicativos foram usados pela última vez |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | O último uso não foi verificado para {0} aplicativos: limite de tempo atingido |

## pt (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Tamanho do texto |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | O tamanho do texto na janela. As linhas e os controlos só crescem o que o texto precisar. A janela segue a escolha de imediato. |
| `TextSize_Standard` | Standard | Padrão |
| `TextSize_Larger` | Larger | Maior |
| `TextSize_Largest` | Largest | Máximo |
| `Column_LastUsed` | Last used (estimated) | Última utilização (estimada) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Uma estimativa. A data vem da melhor fonte que tiver uma: a lista UserAssist do utilizador atual ou a pasta Prefetch. Contam apenas os programas que o utilizador atual iniciou a partir do shell do Windows. Inícios por outros utilizadores, por serviços ou a partir da linha de comandos não são contados. Pode estar errada ou em falta. Uma célula vazia significa que nenhuma fonte tem uma data. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Última utilização estimada: {0}. Origem: {1}. Contam apenas os inícios a partir do shell pelo utilizador atual, não os inícios por outros utilizadores, por serviços ou a partir da linha de comandos. Isto é uma estimativa e pode estar errada ou em falta. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist do utilizador atual, associado pelo caminho do ficheiro do programa |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist do utilizador atual, associado apenas pelo nome do ficheiro |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | pasta Prefetch, associada pelo nome do ficheiro |
| `LastUsed_NotChecked` | Not checked: time limit reached | Não verificado: limite de tempo atingido |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Sem data. Nenhuma origem neste computador indica quando a aplicação foi utilizada pela última vez. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | A estimar quando as aplicações foram utilizadas pela última vez |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | A última utilização não foi verificada para {0} aplicações: limite de tempo atingido |

## ru (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Размер текста |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Размер текста в окне. Строки и элементы управления увеличиваются только настолько, насколько нужно тексту. Окно сразу применяет выбор. |
| `TextSize_Standard` | Standard | Стандартный |
| `TextSize_Larger` | Larger | Увеличенный |
| `TextSize_Largest` | Largest | Максимальный |
| `Column_LastUsed` | Last used (estimated) | Последнее использование (оценка) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Оценка. Дата берётся из лучшего источника, который её имеет: списка UserAssist текущего пользователя или папки Prefetch. Учитываются только программы, которые текущий пользователь запустил из оболочки Windows. Запуски другими пользователями, службами или из командной строки не учитываются. Дата может быть неверной или отсутствовать. Пустая ячейка означает, что ни один источник не имеет даты. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Оценка последнего использования: {0}. Источник: {1}. Учитываются только запуски из оболочки текущим пользователем, а не запуски другими пользователями, службами или из командной строки. Это оценка, она может быть неверной или отсутствовать. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist текущего пользователя, сопоставление по пути к файлу программы |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist текущего пользователя, сопоставление только по имени файла |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | папка Prefetch, сопоставление по имени файла |
| `LastUsed_NotChecked` | Not checked: time limit reached | Не проверено: достигнут предел времени |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Нет даты. Ни один источник на этом компьютере не показывает, когда приложение использовалось в последний раз. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Оценка времени последнего использования приложений |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Последнее использование не проверено для приложений: {0}. Достигнут предел времени |

## sl (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Velikost besedila |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Velikost besedila v oknu. Vrstice in kontrolniki se povečajo le toliko, kot besedilo potrebuje. Okno takoj upošteva izbiro. |
| `TextSize_Standard` | Standard | Standardna |
| `TextSize_Larger` | Larger | Večja |
| `TextSize_Largest` | Largest | Največja |
| `Column_LastUsed` | Last used (estimated) | Nazadnje uporabljeno (ocena) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Ocena. Datum izvira iz najboljšega vira, ki ga ima: seznama UserAssist trenutnega uporabnika ali mape Prefetch. Štejejo samo programi, ki jih je trenutni uporabnik zagnal iz lupine Windows. Zagoni drugih uporabnikov, storitev ali iz ukazne vrstice se ne štejejo. Lahko je napačen ali manjka. Prazna celica pomeni, da noben vir nima datuma. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Ocenjena zadnja uporaba: {0}. Vir: {1}. Štejejo samo zagoni iz lupine s strani trenutnega uporabnika, ne zagoni drugih uporabnikov, storitev ali iz ukazne vrstice. To je ocena in je lahko napačna ali manjka. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist trenutnega uporabnika, ujemanje po poti datoteke programa |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist trenutnega uporabnika, ujemanje samo po imenu datoteke |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | mapa Prefetch, ujemanje po imenu datoteke |
| `LastUsed_NotChecked` | Not checked: time limit reached | Ni preverjeno: dosežena časovna omejitev |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Brez datuma. Noben vir v tem računalniku ne pove, kdaj je bil program nazadnje uporabljen. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Ocenjevanje zadnje uporabe programov |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Zadnja uporaba ni bila preverjena za {0} aplikacij: dosežena časovna omejitev |

## sv (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Textstorlek |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Storleken på texten i fönstret. Rader och kontroller växer bara så mycket som texten behöver. Fönstret följer valet direkt. |
| `TextSize_Standard` | Standard | Standard |
| `TextSize_Larger` | Larger | Större |
| `TextSize_Largest` | Largest | Störst |
| `Column_LastUsed` | Last used (estimated) | Senast använd (uppskattad) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | En uppskattning. Datumet kommer från den bästa källan som har ett: UserAssist-listan för den aktuella användaren eller mappen Prefetch. Bara program som den aktuella användaren startat från Windows-skalet räknas. Starter av andra användare, av tjänster eller från kommandoraden räknas inte. Den kan vara fel eller saknas. En tom cell betyder att ingen källa har ett datum. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Uppskattad senaste användning: {0}. Källa: {1}. Bara starter från skalet av den aktuella användaren räknas, inte starter av andra användare, av tjänster eller från kommandoraden. Detta är en uppskattning och kan vara fel eller saknas. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist för den aktuella användaren, matchad med sökvägen till programfilen |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist för den aktuella användaren, matchad endast med filnamnet |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | mappen Prefetch, matchad med filnamnet |
| `LastUsed_NotChecked` | Not checked: time limit reached | Inte kontrollerad: tidsgränsen nåddes |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Inget datum. Ingen källa på den här datorn anger när programmet användes senast. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Uppskattar när programmen användes senast |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Senaste användning kontrollerades inte för {0} program: tidsgränsen nåddes |

## tr (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Metin boyutu |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Penceredeki metnin boyutu. Satırlar ve denetimler yalnızca metnin gerektirdiği kadar büyür. Pencere seçimi hemen uygular. |
| `TextSize_Standard` | Standard | Standart |
| `TextSize_Larger` | Larger | Daha büyük |
| `TextSize_Largest` | Largest | En büyük |
| `Column_LastUsed` | Last used (estimated) | Son kullanım (tahmini) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Bir tahmindir. Tarih, tarihi olan en iyi kaynaktan gelir: geçerli kullanıcının UserAssist listesi veya Prefetch klasörü. Yalnızca geçerli kullanıcının Windows kabuğundan başlattığı programlar sayılır. Diğer kullanıcıların, hizmetlerin veya komut satırının başlatmaları sayılmaz. Yanlış olabilir veya eksik olabilir. Boş bir hücre, hiçbir kaynağın tarihi olmadığı anlamına gelir. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Tahmini son kullanım: {0}. Kaynak: {1}. Yalnızca geçerli kullanıcının kabuktan başlatmaları sayılır; diğer kullanıcıların, hizmetlerin veya komut satırının başlatmaları sayılmaz. Bu bir tahmindir ve yanlış olabilir veya eksik olabilir. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | Geçerli kullanıcının UserAssist listesi, program dosyasının yoluyla eşleştirildi |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | Geçerli kullanıcının UserAssist listesi, yalnızca dosya adıyla eşleştirildi |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch klasörü, dosya adıyla eşleştirildi |
| `LastUsed_NotChecked` | Not checked: time limit reached | Denetlenmedi: zaman sınırına ulaşıldı |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Tarih yok. Bu bilgisayardaki hiçbir kaynak uygulamanın en son ne zaman kullanıldığını belirtmiyor. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Uygulamaların son kullanım zamanı tahmin ediliyor |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | {0} uygulama için son kullanım denetlenmedi: zaman sınırına ulaşıldı |

## uk (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Розмір тексту |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Розмір тексту у вікні. Рядки та елементи керування збільшуються лише настільки, наскільки потрібно тексту. Вікно одразу застосовує вибір. |
| `TextSize_Standard` | Standard | Стандартний |
| `TextSize_Larger` | Larger | Збільшений |
| `TextSize_Largest` | Largest | Максимальний |
| `Column_LastUsed` | Last used (estimated) | Останнє використання (оцінка) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Оцінка. Дата береться з найкращого джерела, яке її має: списку UserAssist поточного користувача або папки Prefetch. Враховуються лише програми, які поточний користувач запустив з оболонки Windows. Запуски іншими користувачами, службами або з командного рядка не враховуються. Вона може бути неправильною або відсутньою. Порожня клітинка означає, що жодне джерело не має дати. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Оцінка останнього використання: {0}. Джерело: {1}. Враховуються лише запуски з оболонки поточним користувачем, а не запуски іншими користувачами, службами або з командного рядка. Це оцінка, вона може бути неправильною або відсутньою. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist поточного користувача, зіставлення за шляхом до файлу програми |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist поточного користувача, зіставлення лише за іменем файлу |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | папка Prefetch, зіставлення за іменем файлу |
| `LastUsed_NotChecked` | Not checked: time limit reached | Не перевірено: досягнуто ліміт часу |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Немає дати. Жодне джерело на цьому комп'ютері не показує, коли програму востаннє використовували. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Оцінювання часу останнього використання програм |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Останнє використання не перевірено для застосунків: {0}. Досягнуто ліміт часу |

## vi (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | Cỡ chữ |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | Cỡ chữ trong cửa sổ. Các hàng và điều khiển chỉ lớn lên đến mức chữ cần. Cửa sổ áp dụng lựa chọn ngay. |
| `TextSize_Standard` | Standard | Tiêu chuẩn |
| `TextSize_Larger` | Larger | Lớn hơn |
| `TextSize_Largest` | Largest | Lớn nhất |
| `Column_LastUsed` | Last used (estimated) | Dùng lần cuối (ước tính) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | Đây là ước tính. Ngày lấy từ nguồn tốt nhất có ngày: danh sách UserAssist của người dùng hiện tại hoặc thư mục Prefetch. Chỉ tính các chương trình mà người dùng hiện tại đã khởi động từ shell của Windows. Các lần khởi động bởi người dùng khác, bởi dịch vụ hoặc từ dòng lệnh không được tính. Ngày có thể sai hoặc thiếu. Ô trống nghĩa là không có nguồn nào có ngày. |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | Lần dùng gần nhất ước tính: {0}. Nguồn: {1}. Chỉ tính các lần khởi động từ shell bởi người dùng hiện tại, không tính các lần khởi động bởi người dùng khác, bởi dịch vụ hoặc từ dòng lệnh. Đây là ước tính và có thể sai hoặc thiếu. |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | UserAssist của người dùng hiện tại, khớp theo đường dẫn của tệp chương trình |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | UserAssist của người dùng hiện tại, chỉ khớp theo tên tệp |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | thư mục Prefetch, khớp theo tên tệp |
| `LastUsed_NotChecked` | Not checked: time limit reached | Chưa kiểm tra: đã hết giới hạn thời gian |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | Không có ngày. Không nguồn nào trên máy tính này cho biết lần dùng cuối của ứng dụng. |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | Đang ước tính lần dùng cuối của các ứng dụng |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | Chưa kiểm tra lần dùng gần nhất của {0} ứng dụng: đã hết giới hạn thời gian |

## zh-Hans (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | 文本大小 |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | 窗口中文本的大小。行和控件只会按文本需要增大。窗口会立即应用所选项。 |
| `TextSize_Standard` | Standard | 标准 |
| `TextSize_Larger` | Larger | 较大 |
| `TextSize_Largest` | Largest | 最大 |
| `Column_LastUsed` | Last used (estimated) | 上次使用(估计) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | 这是估计值。日期来自拥有日期的最佳来源：当前用户的 UserAssist 列表或 Prefetch 文件夹。只统计当前用户从 Windows 外壳启动的程序。其他用户、服务或命令行的启动不计入。该日期可能有误或缺失。空单元格表示没有来源有日期。 |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | 估计的上次使用时间：{0}。来源：{1}。只统计当前用户从外壳启动的程序，其他用户、服务或命令行的启动不计入。这是估计值，可能有误或缺失。 |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | 当前用户的 UserAssist,按程序文件的路径匹配 |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | 当前用户的 UserAssist,仅按文件名匹配 |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch 文件夹,按文件名匹配 |
| `LastUsed_NotChecked` | Not checked: time limit reached | 未检查：已达到时间限制 |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | 无日期。此计算机上没有任何来源说明应用程序上次使用的时间。 |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | 正在估计应用程序上次使用的时间 |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | 未检查 {0} 个应用程序的上次使用时间：已达到时间限制 |

## zh-Hant (text size and last used)

| Key | English | Current text |
|---|---|---|
| `Appearance_TextSize` | Text size | 文字大小 |
| `Appearance_TextSizeTooltip` | The size of the text in the window. Rows and controls grow only as far as the text needs. The window follows the choice at once. | 視窗中文字的大小。列和控制項只會依文字所需增大。視窗會立即套用所選項目。 |
| `TextSize_Standard` | Standard | 標準 |
| `TextSize_Larger` | Larger | 較大 |
| `TextSize_Largest` | Largest | 最大 |
| `Column_LastUsed` | Last used (estimated) | 上次使用(估計) |
| `Column_LastUsedTooltip` | An estimate. The date comes from the best source that has one: the UserAssist list of the current user, or the Prefetch folder. It counts only programs that the current user started from the Windows shell. Starts by other users, by services or from the command line are not counted. It can be wrong or missing. An empty cell means that no source has a date. | 這是估計值。日期來自擁有日期的最佳來源：目前使用者的 UserAssist 清單或 Prefetch 資料夾。只計算目前使用者從 Windows 殼層啟動的程式。其他使用者、服務或命令列的啟動不計入。日期可能有誤或遺失。空白儲存格表示沒有來源有日期。 |
| `LastUsed_Tooltip` | Estimated last use: {0}. Source: {1}. Only starts from the shell by the current user count, not starts by other users, by services or from the command line. This is an estimate and can be wrong or missing. | 估計的上次使用時間：{0}。來源：{1}。只計算目前使用者從殼層啟動的程式，其他使用者、服務或命令列的啟動不計入。這是估計值，可能有誤或遺失。 |
| `LastUsed_SourceUserAssistPath` | UserAssist of the current user, matched by the path of the program file | 目前使用者的 UserAssist,依程式檔案的路徑比對 |
| `LastUsed_SourceUserAssistName` | UserAssist of the current user, matched by the file name only | 目前使用者的 UserAssist,僅依檔案名稱比對 |
| `LastUsed_SourcePrefetch` | Prefetch folder, matched by the file name | Prefetch 資料夾,依檔案名稱比對 |
| `LastUsed_NotChecked` | Not checked: time limit reached | 未檢查：已達到時間限制 |
| `LastUsed_Unknown` | No date. No source on this computer says when the application was last used. | 無日期。此電腦上沒有任何來源說明應用程式上次使用的時間。 |
| `Status_EstimatingLastUse` | Estimating when the applications were last used | 正在估計應用程式上次使用的時間 |
| `Status_LastUseTimeLimit` | Last use not checked for {0} applications: time limit reached | 未檢查 {0} 個應用程式的上次使用時間：已達到時間限制 |

# Audit 2: the texts added after the first audit

The first audit (pull request 191) checked the texts that existed then. After it, 61 keys were added to the Avalonia window. A second back-translation audit checked these 61 keys in all 23 languages (1403 texts). For each text the auditor translated the target text back to English without the English source, then compared the result with the English text and with the place where the window shows the text (button, label, tooltip, status line, confirmation question, accessible name of a row). Classes: OK (same meaning, natural), awkward (understandable but unnatural, or not the same term as the rest of the language file), wrong (the meaning changed), broken (a placeholder is lost or damaged, the markup is damaged, or two scripts are mixed). A script checked the placeholders {0} to {3} of every text mechanically: all 1403 texts keep them. No text has mixed script and no text is untranslated (the words Standard, Compact and Service are the same in some Latin languages and are correct).

The audit found no wrong text and no broken text. It found 54 awkward texts and fixed all of them. The auditor checked in particular: Delete and Disable (no destructive button reads as harmless, no Disable reads as Delete), Enabled, Disabled and Unknown, the confirmation question of the delete (it tells that the delete cannot be undone and offers to disable instead), the right-to-left text of Arabic and the text without spaces of Japanese and Chinese. The counts use text that is neutral for the number ("Entries shown: {0}, total: {1}").

## New keys (61)

Density (5, in the density section above): Appearance_Density, Appearance_DensityTooltip, Density_Compact, Density_Standard, Density_Comfortable

Icon size and links (14, in the icon size and links section above): Column_SupportLink, Column_UpdateLink, Command_OpenSupportLink, Command_CopySupportLink, Command_OpenUpdateLink, Command_CopyUpdateLink, Open_SupportLinkDone, Open_UpdateLinkDone, Copy_LinkDone, Appearance_IconSize, Appearance_IconSizeTooltip, IconSize_Small, IconSize_Medium, IconSize_Large

Switch (2, the On and Off of the toggle switches): Switch_On, Switch_Off

Startup manager (40, with the tables in the startup manager section below): Command_StartupManager, Startup_Title, Startup_Lead, Startup_Search, Startup_TypeLabel, Startup_TypeAll, Startup_TypeStartup, Startup_TypeTask, Startup_TypeBrowser, Startup_TypeService, Startup_List, Startup_StateEnabled, Startup_StateDisabled, Startup_RowName, Startup_Disable, Startup_Enable, Startup_Delete, Startup_OpenLocation, Startup_OpenFolder, Startup_Loading, Startup_Empty, Startup_NoMatch, Startup_Count, Startup_LoadFailed, Startup_StatusDisabled, Startup_StatusEnabled, Startup_StatusDeleted, Startup_ChangeFailed, Startup_DeleteFailed, Startup_OpenFailed, Startup_Gone, Startup_ServiceReadOnly, Startup_NotChanged, Startup_StateUnknown, Startup_StateNotReadable, Startup_NotDeleted, Startup_AccessDenied, Startup_NoLocation, Startup_ConfirmTitle, Startup_ConfirmBody

The English text of these 61 keys did not change after the first audit. The first audit checked the keys that were in Strings.resx at that time (624 keys at commit 9b37f952).

## Counts per language (61 texts each)

| Language | OK | Awkward | Wrong | Broken | Fixed |
|---|---|---|---|---|---|
| ar | 61 | 0 | 0 | 0 | 0 |
| cs | 54 | 7 | 0 | 0 | 7 |
| de | 61 | 0 | 0 | 0 | 0 |
| el | 61 | 0 | 0 | 0 | 0 |
| es | 55 | 6 | 0 | 0 | 6 |
| fr | 59 | 2 | 0 | 0 | 2 |
| hu | 59 | 2 | 0 | 0 | 2 |
| id | 60 | 1 | 0 | 0 | 1 |
| it | 59 | 2 | 0 | 0 | 2 |
| ja | 44 | 17 | 0 | 0 | 17 |
| ko | 60 | 1 | 0 | 0 | 1 |
| nl | 61 | 0 | 0 | 0 | 0 |
| pl | 61 | 0 | 0 | 0 | 0 |
| pt-BR | 61 | 0 | 0 | 0 | 0 |
| pt | 61 | 0 | 0 | 0 | 0 |
| ru | 61 | 0 | 0 | 0 | 0 |
| sl | 61 | 0 | 0 | 0 | 0 |
| sv | 60 | 1 | 0 | 0 | 1 |
| tr | 60 | 1 | 0 | 0 | 1 |
| uk | 61 | 0 | 0 | 0 | 0 |
| vi | 61 | 0 | 0 | 0 | 0 |
| zh-Hans | 54 | 7 | 0 | 0 | 7 |
| zh-Hant | 54 | 7 | 0 | 0 | 7 |
| Total | 1349 | 54 | 0 | 0 | 54 |

The awkward texts that the audit fixed:

- cs: Startup_Delete, Startup_StatusDeleted, Startup_DeleteFailed, Startup_ServiceReadOnly, Startup_NotDeleted, Startup_ConfirmTitle, Startup_ConfirmBody. The new texts said Odstranit (remove) for Delete. The rest of the Czech file says Smazat (delete) for the same action, so the new texts now say Smazat.
- es: Startup_Delete, Startup_StatusDeleted, Startup_DeleteFailed, Startup_ServiceReadOnly, Startup_NotDeleted, Startup_ConfirmTitle. The new texts said Eliminar. The leftovers view of the Spanish file says Borrar for Delete, so the new texts now say Borrar.
- fr, it: Startup_StateNotReadable, Startup_NotDeleted. Both texts used the typographic apostrophe while the rest of the file uses the straight apostrophe.
- hu: Command_StartupManager, Startup_Title. "Indítópult-kezelő" names a launcher or a dock, not the startup entries. Now "Indításkezelő", the same word as the other Hungarian startup texts.
- id: Density_Comfortable. "Lega" means relieved. Now "Nyaman".
- ja: 16 texts said エントリ for an entry, while the rest of the Japanese file says 項目 (for example "スタートアップ項目: {0}件"). Now 項目. Appearance_IconSizeTooltip: "一覧は選択にすぐ従います" was stiff, now "選択はすぐに一覧に反映されます".
- ko: Appearance_IconSizeTooltip: "목록은 선택을 바로 따릅니다" was stiff, now "선택하면 목록에 바로 반영됩니다".
- sv: Startup_ServiceReadOnly: "ändrar eller tar inte bort den" has a wrong negation order and can read as "changes it, or does not remove it". Now "varken ändrar eller tar bort den".
- tr: Startup_NotDeleted said "girdi" for the entry, all other new texts say "öğe". Now "öğe".
- zh-Hans, zh-Hant: seven texts (Startup_RowName, Startup_Count, Startup_LoadFailed, Startup_ChangeFailed, Startup_DeleteFailed, Startup_OpenFailed, Startup_ConfirmBody) used the ASCII colon and a space, while the rest of the Chinese files use the full-width colon "：" without a space. Now the full-width colon.

The worst finding is the sv text of Startup_ServiceReadOnly, because the negation could change the meaning (a window that "changes" a service). No text was wrong in a way that reverses a destructive action.

Not verified: no native speaker has read these texts or the fixes. The audit is a back-translation by the same kind of model that made the translations.

## Checklist for the native volunteer (new keys)

Read the table of your language in the startup manager section below and the density and the icon size and links sections above. Check in this order:

1. Delete, Disable and Enable: Startup_Delete must say that the entry is removed from the computer (not "hide" or "remove from the list"). Startup_Disable must say that the entry stays and does not start. The question Startup_ConfirmTitle must be a delete question and Startup_ConfirmBody must say "cannot be undone" and offer Disable as the way to keep the entry.
2. The state words Startup_StateEnabled, Startup_StateDisabled and Startup_StateUnknown are read aloud in the accessible name of a row (Startup_RowName: name, type, state, command). Check that they are single words and that Unknown does not read as Disabled.
3. The status lines Startup_StatusDisabled, Startup_StatusEnabled and Startup_StatusDeleted take the name of the entry in {0}. Check that the order of the words works with a long name.
4. The error lines (Startup_ChangeFailed, Startup_DeleteFailed, Startup_OpenFailed, Startup_LoadFailed) end with {1} or {0}, a reason in the language of the system. Check that the colon and the space are correct for your language.
5. Startup_ServiceReadOnly must say that a service is only listed and that the window does not change or delete it.
6. The switch words Switch_On and Switch_Off are on a small toggle. They must be short.
7. Keep a label short: the column headers, the buttons and the three density levels have a fixed width.
8. Right-to-left languages (ar): check that {0} and the colon do not jump to the wrong side of the line.

## ar (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | مدير بدء التشغيل |
| `Startup_Title` | Startup manager | مدير بدء التشغيل |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | البرامج والمهام المجدولة وإضافات المتصفح والخدمات التي تبدأ من تلقاء نفسها. يبقى الإدخال المعطّل على الكمبيوتر ولا يبدأ. |
| `Startup_Search` | Search startup entries | بحث في إدخالات بدء التشغيل |
| `Startup_TypeLabel` | Type | النوع |
| `Startup_TypeAll` | All types | كل الأنواع |
| `Startup_TypeStartup` | Startup entry | إدخال بدء تشغيل |
| `Startup_TypeTask` | Scheduled task | مهمة مجدولة |
| `Startup_TypeBrowser` | Browser add-on | إضافة متصفح |
| `Startup_TypeService` | Service | خدمة |
| `Startup_List` | Startup entries | إدخالات بدء التشغيل |
| `Startup_StateEnabled` | Enabled | مفعّل |
| `Startup_StateDisabled` | Disabled | معطّل |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}، {1}، {2}. الأمر: {3} |
| `Startup_Disable` | Disable | تعطيل |
| `Startup_Enable` | Enable | تفعيل |
| `Startup_Delete` | Delete | حذف |
| `Startup_OpenLocation` | Open location | فتح الموقع |
| `Startup_OpenFolder` | Open folder | فتح المجلد |
| `Startup_Loading` | Reading the startup entries | جارٍ قراءة إدخالات بدء التشغيل |
| `Startup_Empty` | No startup entries found. | لم يتم العثور على إدخالات بدء التشغيل. |
| `Startup_NoMatch` | No entry matches the search. | لا يوجد إدخال يطابق البحث. |
| `Startup_Count` | Entries shown: {0}, total: {1} | الإدخالات المعروضة: {0}، الإجمالي: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | تعذّرت قراءة إدخالات بدء التشغيل: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | تم تعطيل {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | تم تفعيل {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | تم حذف {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | لم يتم تغيير {0}: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | لم يتم حذف {0}: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | تعذّر عرض {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | الإدخال غير موجود في آخر قائمة تمت قراءتها. أعد تحميل القائمة. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | الخدمة مدرجة هنا فقط. لا تغيّر هذه النافذة الخدمة ولا تحذفها. |
| `Startup_NotChanged` | The entry kept its state. | احتفظ الإدخال بحالته. |
| `Startup_StateUnknown` | Unknown | غير معروف |
| `Startup_StateNotReadable` | The state of the task cannot be read. | تعذرت قراءة حالة المهمة. |
| `Startup_NotDeleted` | The entry is still there after the delete. | الإدخال ما زال موجودا بعد الحذف. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | تم رفض الوصول. شغّل البرنامج كمسؤول لتغيير هذا الإدخال. |
| `Startup_NoLocation` | This entry has no place to show. | ليس لهذا الإدخال موقع لعرضه. |
| `Startup_ConfirmTitle` | Delete this startup entry? | هل تريد حذف إدخال بدء التشغيل هذا؟ |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | ستتم إزالة {0} من الكمبيوتر. الموقع: {1}. لا يمكن التراجع عن ذلك. للاحتفاظ بالإدخال، عطّله بدلاً من ذلك. |
| `Switch_On` | On | تشغيل |
| `Switch_Off` | Off | إيقاف |

## cs (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Správce spouštění |
| `Startup_Title` | Startup manager | Správce spouštění |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programy, naplánované úlohy, doplňky prohlížeče a služby, které se spouštějí samy. Zakázaná položka zůstane v počítači a nespustí se. |
| `Startup_Search` | Search startup entries | Hledat položky spouštění |
| `Startup_TypeLabel` | Type | Typ |
| `Startup_TypeAll` | All types | Všechny typy |
| `Startup_TypeStartup` | Startup entry | Položka spouštění |
| `Startup_TypeTask` | Scheduled task | Naplánovaná úloha |
| `Startup_TypeBrowser` | Browser add-on | Doplněk prohlížeče |
| `Startup_TypeService` | Service | Služba |
| `Startup_List` | Startup entries | Položky spouštění |
| `Startup_StateEnabled` | Enabled | Povoleno |
| `Startup_StateDisabled` | Disabled | Zakázáno |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Příkaz: {3} |
| `Startup_Disable` | Disable | Zakázat |
| `Startup_Enable` | Enable | Povolit |
| `Startup_Delete` | Delete | Smazat |
| `Startup_OpenLocation` | Open location | Otevřít umístění |
| `Startup_OpenFolder` | Open folder | Otevřít složku |
| `Startup_Loading` | Reading the startup entries | Čtení položek spouštění |
| `Startup_Empty` | No startup entries found. | Nebyly nalezeny žádné položky spouštění. |
| `Startup_NoMatch` | No entry matches the search. | Hledání neodpovídá žádná položka. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Zobrazené položky: {0}, celkem: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Položky spouštění se nepodařilo přečíst: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Zakázáno: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Povoleno: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Smazáno: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Položka {0} nebyla změněna: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Položka {0} nebyla smazána: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Položku {0} se nepodařilo zobrazit: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Položka není v naposledy přečteném seznamu. Načtěte seznam znovu. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Služba je zde jen uvedena. Toto okno ji nemění ani nemaže. |
| `Startup_NotChanged` | The entry kept its state. | Položka si ponechala svůj stav. |
| `Startup_StateUnknown` | Unknown | Neznámý |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Stav úlohy nelze přečíst. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Položka po smazání stále existuje. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Přístup byl odepřen. Chcete-li tuto položku změnit, spusťte program jako správce. |
| `Startup_NoLocation` | This entry has no place to show. | Tato položka nemá umístění, které by šlo zobrazit. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Smazat tuto položku spouštění? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Položka {0} bude z počítače smazána. Umístění: {1}. Tuto akci nelze vrátit zpět. Chcete-li položku zachovat, raději ji zakažte. |
| `Switch_On` | On | Zapnuto |
| `Switch_Off` | Off | Vypnuto |

## de (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Autostart-Manager |
| `Startup_Title` | Startup manager | Autostart-Manager |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programme, geplante Aufgaben, Browser-Erweiterungen und Dienste, die von selbst starten. Ein deaktivierter Eintrag bleibt auf dem Computer und startet nicht. |
| `Startup_Search` | Search startup entries | Autostart-Einträge durchsuchen |
| `Startup_TypeLabel` | Type | Typ |
| `Startup_TypeAll` | All types | Alle Typen |
| `Startup_TypeStartup` | Startup entry | Autostart-Eintrag |
| `Startup_TypeTask` | Scheduled task | Geplante Aufgabe |
| `Startup_TypeBrowser` | Browser add-on | Browser-Erweiterung |
| `Startup_TypeService` | Service | Dienst |
| `Startup_List` | Startup entries | Autostart-Einträge |
| `Startup_StateEnabled` | Enabled | Aktiviert |
| `Startup_StateDisabled` | Disabled | Deaktiviert |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Befehl: {3} |
| `Startup_Disable` | Disable | Deaktivieren |
| `Startup_Enable` | Enable | Aktivieren |
| `Startup_Delete` | Delete | Löschen |
| `Startup_OpenLocation` | Open location | Speicherort öffnen |
| `Startup_OpenFolder` | Open folder | Ordner öffnen |
| `Startup_Loading` | Reading the startup entries | Autostart-Einträge werden gelesen |
| `Startup_Empty` | No startup entries found. | Keine Autostart-Einträge gefunden. |
| `Startup_NoMatch` | No entry matches the search. | Kein Eintrag entspricht der Suche. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Angezeigte Einträge: {0}, insgesamt: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Die Autostart-Einträge konnten nicht gelesen werden: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} deaktiviert. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} aktiviert. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} gelöscht. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} wurde nicht geändert: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} wurde nicht gelöscht: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | {0} konnte nicht angezeigt werden: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Der Eintrag ist nicht in der zuletzt gelesenen Liste. Laden Sie die Liste neu. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Ein Dienst wird hier nur aufgelistet. Dieses Fenster ändert oder löscht ihn nicht. |
| `Startup_NotChanged` | The entry kept its state. | Der Eintrag hat seinen Zustand behalten. |
| `Startup_StateUnknown` | Unknown | Unbekannt |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Der Status der Aufgabe kann nicht gelesen werden. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Der Eintrag ist nach dem Löschen noch vorhanden. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Zugriff verweigert. Führen Sie das Programm als Administrator aus, um diesen Eintrag zu ändern. |
| `Startup_NoLocation` | This entry has no place to show. | Dieser Eintrag hat keinen Speicherort zum Anzeigen. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Diesen Autostart-Eintrag löschen? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} wird vom Computer entfernt. Speicherort: {1}. Das kann nicht rückgängig gemacht werden. Um den Eintrag zu behalten, deaktivieren Sie ihn stattdessen. |
| `Switch_On` | On | Ein |
| `Switch_Off` | Off | Aus |

## el (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Διαχείριση εκκίνησης |
| `Startup_Title` | Startup manager | Διαχείριση εκκίνησης |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Προγράμματα, προγραμματισμένες εργασίες, πρόσθετα προγράμματος περιήγησης και υπηρεσίες που ξεκινούν μόνα τους. Μια απενεργοποιημένη καταχώρηση παραμένει στον υπολογιστή και δεν ξεκινά. |
| `Startup_Search` | Search startup entries | Αναζήτηση καταχωρήσεων εκκίνησης |
| `Startup_TypeLabel` | Type | Τύπος |
| `Startup_TypeAll` | All types | Όλοι οι τύποι |
| `Startup_TypeStartup` | Startup entry | Καταχώρηση εκκίνησης |
| `Startup_TypeTask` | Scheduled task | Προγραμματισμένη εργασία |
| `Startup_TypeBrowser` | Browser add-on | Πρόσθετο προγράμματος περιήγησης |
| `Startup_TypeService` | Service | Υπηρεσία |
| `Startup_List` | Startup entries | Καταχωρήσεις εκκίνησης |
| `Startup_StateEnabled` | Enabled | Ενεργοποιημένη |
| `Startup_StateDisabled` | Disabled | Απενεργοποιημένη |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Εντολή: {3} |
| `Startup_Disable` | Disable | Απενεργοποίηση |
| `Startup_Enable` | Enable | Ενεργοποίηση |
| `Startup_Delete` | Delete | Διαγραφή |
| `Startup_OpenLocation` | Open location | Άνοιγμα τοποθεσίας |
| `Startup_OpenFolder` | Open folder | Άνοιγμα φακέλου |
| `Startup_Loading` | Reading the startup entries | Ανάγνωση των καταχωρήσεων εκκίνησης |
| `Startup_Empty` | No startup entries found. | Δεν βρέθηκαν καταχωρήσεις εκκίνησης. |
| `Startup_NoMatch` | No entry matches the search. | Καμία καταχώρηση δεν ταιριάζει με την αναζήτηση. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Καταχωρήσεις που εμφανίζονται: {0}, σύνολο: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Δεν ήταν δυνατή η ανάγνωση των καταχωρήσεων εκκίνησης: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Απενεργοποιήθηκε: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Ενεργοποιήθηκε: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Διαγράφηκε: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Η καταχώρηση {0} δεν άλλαξε: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Η καταχώρηση {0} δεν διαγράφηκε: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Δεν ήταν δυνατή η εμφάνιση της καταχώρησης {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Η καταχώρηση δεν υπάρχει στην τελευταία λίστα που διαβάστηκε. Φορτώστε ξανά τη λίστα. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Μια υπηρεσία εμφανίζεται εδώ μόνο στη λίστα. Αυτό το παράθυρο δεν την αλλάζει ούτε τη διαγράφει. |
| `Startup_NotChanged` | The entry kept its state. | Η καταχώρηση διατήρησε την κατάστασή της. |
| `Startup_StateUnknown` | Unknown | Άγνωστο |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Δεν είναι δυνατή η ανάγνωση της κατάστασης της εργασίας. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Η καταχώρηση υπάρχει ακόμα μετά τη διαγραφή. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Δεν επιτρέπεται η πρόσβαση. Εκτελέστε το πρόγραμμα ως διαχειριστής για να αλλάξετε αυτήν την καταχώρηση. |
| `Startup_NoLocation` | This entry has no place to show. | Αυτή η καταχώρηση δεν έχει τοποθεσία για εμφάνιση. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Να διαγραφεί αυτή η καταχώρηση εκκίνησης; |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Η καταχώρηση {0} θα αφαιρεθεί από τον υπολογιστή. Τοποθεσία: {1}. Η ενέργεια δεν αναιρείται. Για να κρατήσετε την καταχώρηση, απενεργοποιήστε την. |
| `Switch_On` | On | Ενεργό |
| `Switch_Off` | Off | Ανενεργό |

## es (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Administrador de inicio |
| `Startup_Title` | Startup manager | Administrador de inicio |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programas, tareas programadas, complementos del navegador y servicios que se inician solos. Una entrada deshabilitada permanece en el equipo y no se inicia. |
| `Startup_Search` | Search startup entries | Buscar entradas de inicio |
| `Startup_TypeLabel` | Type | Tipo |
| `Startup_TypeAll` | All types | Todos los tipos |
| `Startup_TypeStartup` | Startup entry | Entrada de inicio |
| `Startup_TypeTask` | Scheduled task | Tarea programada |
| `Startup_TypeBrowser` | Browser add-on | Complemento del navegador |
| `Startup_TypeService` | Service | Servicio |
| `Startup_List` | Startup entries | Entradas de inicio |
| `Startup_StateEnabled` | Enabled | Habilitada |
| `Startup_StateDisabled` | Disabled | Deshabilitada |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Comando: {3} |
| `Startup_Disable` | Disable | Deshabilitar |
| `Startup_Enable` | Enable | Habilitar |
| `Startup_Delete` | Delete | Borrar |
| `Startup_OpenLocation` | Open location | Abrir ubicación |
| `Startup_OpenFolder` | Open folder | Abrir carpeta |
| `Startup_Loading` | Reading the startup entries | Leyendo las entradas de inicio |
| `Startup_Empty` | No startup entries found. | No se encontraron entradas de inicio. |
| `Startup_NoMatch` | No entry matches the search. | Ninguna entrada coincide con la búsqueda. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Entradas mostradas: {0}, total: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | No se pudieron leer las entradas de inicio: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} deshabilitada. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} habilitada. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} borrada. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} no se cambió: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} no se borró: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | No se pudo mostrar {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | La entrada no está en la última lista leída. Vuelva a cargar la lista. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Un servicio solo aparece en la lista. Esta ventana no lo cambia ni lo borra. |
| `Startup_NotChanged` | The entry kept its state. | La entrada mantuvo su estado. |
| `Startup_StateUnknown` | Unknown | Desconocido |
| `Startup_StateNotReadable` | The state of the task cannot be read. | No se puede leer el estado de la tarea. |
| `Startup_NotDeleted` | The entry is still there after the delete. | La entrada sigue existiendo después de borrarla. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Acceso denegado. Ejecute el programa como administrador para cambiar esta entrada. |
| `Startup_NoLocation` | This entry has no place to show. | Esta entrada no tiene ubicación que mostrar. |
| `Startup_ConfirmTitle` | Delete this startup entry? | ¿Borrar esta entrada de inicio? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} se quitará del equipo. Ubicación: {1}. No se puede deshacer. Para conservar la entrada, deshabilítela en su lugar. |
| `Switch_On` | On | Activado |
| `Switch_Off` | Off | Desactivado |

## fr (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Gestionnaire de démarrage |
| `Startup_Title` | Startup manager | Gestionnaire de démarrage |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programmes, tâches planifiées, modules de navigateur et services qui démarrent seuls. Une entrée désactivée reste sur l'ordinateur et ne démarre pas. |
| `Startup_Search` | Search startup entries | Rechercher dans les entrées de démarrage |
| `Startup_TypeLabel` | Type | Type |
| `Startup_TypeAll` | All types | Tous les types |
| `Startup_TypeStartup` | Startup entry | Entrée de démarrage |
| `Startup_TypeTask` | Scheduled task | Tâche planifiée |
| `Startup_TypeBrowser` | Browser add-on | Module de navigateur |
| `Startup_TypeService` | Service | Service |
| `Startup_List` | Startup entries | Entrées de démarrage |
| `Startup_StateEnabled` | Enabled | Activée |
| `Startup_StateDisabled` | Disabled | Désactivée |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Commande : {3} |
| `Startup_Disable` | Disable | Désactiver |
| `Startup_Enable` | Enable | Activer |
| `Startup_Delete` | Delete | Supprimer |
| `Startup_OpenLocation` | Open location | Ouvrir l'emplacement |
| `Startup_OpenFolder` | Open folder | Ouvrir le dossier |
| `Startup_Loading` | Reading the startup entries | Lecture des entrées de démarrage |
| `Startup_Empty` | No startup entries found. | Aucune entrée de démarrage trouvée. |
| `Startup_NoMatch` | No entry matches the search. | Aucune entrée ne correspond à la recherche. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Entrées affichées : {0}, total : {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Les entrées de démarrage n'ont pas pu être lues : {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} désactivée. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} activée. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} supprimée. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} n'a pas été modifiée : {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} n'a pas été supprimée : {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Impossible d'afficher {0} : {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | L'entrée ne figure pas dans la dernière liste lue. Rechargez la liste. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Un service est seulement listé ici. Cette fenêtre ne le modifie pas et ne le supprime pas. |
| `Startup_NotChanged` | The entry kept its state. | L'entrée a gardé son état. |
| `Startup_StateUnknown` | Unknown | Inconnu |
| `Startup_StateNotReadable` | The state of the task cannot be read. | L'état de la tâche ne peut pas être lu. |
| `Startup_NotDeleted` | The entry is still there after the delete. | L'entrée existe encore après la suppression. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Accès refusé. Exécutez le programme en tant qu'administrateur pour modifier cette entrée. |
| `Startup_NoLocation` | This entry has no place to show. | Cette entrée n'a pas d'emplacement à afficher. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Supprimer cette entrée de démarrage ? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} sera supprimée de l'ordinateur. Emplacement : {1}. Cette action est irréversible. Pour conserver l'entrée, désactivez-la à la place. |
| `Switch_On` | On | Activé |
| `Switch_Off` | Off | Désactivé |

## hu (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Indításkezelő |
| `Startup_Title` | Startup manager | Indításkezelő |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programok, ütemezett feladatok, böngészőbővítmények és szolgáltatások, amelyek maguktól indulnak. A letiltott bejegyzés a számítógépen marad, de nem indul el. |
| `Startup_Search` | Search startup entries | Indítási bejegyzések keresése |
| `Startup_TypeLabel` | Type | Típus |
| `Startup_TypeAll` | All types | Minden típus |
| `Startup_TypeStartup` | Startup entry | Indítási bejegyzés |
| `Startup_TypeTask` | Scheduled task | Ütemezett feladat |
| `Startup_TypeBrowser` | Browser add-on | Böngészőbővítmény |
| `Startup_TypeService` | Service | Szolgáltatás |
| `Startup_List` | Startup entries | Indítási bejegyzések |
| `Startup_StateEnabled` | Enabled | Engedélyezve |
| `Startup_StateDisabled` | Disabled | Letiltva |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Parancs: {3} |
| `Startup_Disable` | Disable | Letiltás |
| `Startup_Enable` | Enable | Engedélyezés |
| `Startup_Delete` | Delete | Törlés |
| `Startup_OpenLocation` | Open location | Hely megnyitása |
| `Startup_OpenFolder` | Open folder | Mappa megnyitása |
| `Startup_Loading` | Reading the startup entries | Az indítási bejegyzések olvasása |
| `Startup_Empty` | No startup entries found. | Nem található indítási bejegyzés. |
| `Startup_NoMatch` | No entry matches the search. | Egy bejegyzés sem felel meg a keresésnek. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Megjelenített bejegyzések: {0}, összesen: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Az indítási bejegyzéseket nem sikerült beolvasni: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Letiltva: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Engedélyezve: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Törölve: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | A(z) {0} bejegyzés nem változott: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | A(z) {0} bejegyzés nem lett törölve: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | A(z) {0} bejegyzést nem sikerült megjeleníteni: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | A bejegyzés nincs az utoljára beolvasott listában. Töltse be újra a listát. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | A szolgáltatás itt csak szerepel a listában. Ez az ablak nem módosítja és nem törli. |
| `Startup_NotChanged` | The entry kept its state. | A bejegyzés megtartotta az állapotát. |
| `Startup_StateUnknown` | Unknown | Ismeretlen |
| `Startup_StateNotReadable` | The state of the task cannot be read. | A feladat állapota nem olvasható. |
| `Startup_NotDeleted` | The entry is still there after the delete. | A bejegyzés a törlés után is megvan. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | A hozzáférés megtagadva. Futtassa a programot rendszergazdaként a bejegyzés módosításához. |
| `Startup_NoLocation` | This entry has no place to show. | Ennek a bejegyzésnek nincs megjeleníthető helye. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Törli ezt az indítási bejegyzést? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | A(z) {0} bejegyzés el lesz távolítva a számítógépről. Hely: {1}. Ez nem vonható vissza. A bejegyzés megtartásához inkább tiltsa le. |
| `Switch_On` | On | Be |
| `Switch_Off` | Off | Ki |

## id (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Pengelola startup |
| `Startup_Title` | Startup manager | Pengelola startup |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Program, tugas terjadwal, pengaya peramban, dan layanan yang berjalan sendiri. Entri yang dinonaktifkan tetap ada di komputer dan tidak berjalan. |
| `Startup_Search` | Search startup entries | Cari entri startup |
| `Startup_TypeLabel` | Type | Jenis |
| `Startup_TypeAll` | All types | Semua jenis |
| `Startup_TypeStartup` | Startup entry | Entri startup |
| `Startup_TypeTask` | Scheduled task | Tugas terjadwal |
| `Startup_TypeBrowser` | Browser add-on | Pengaya peramban |
| `Startup_TypeService` | Service | Layanan |
| `Startup_List` | Startup entries | Entri startup |
| `Startup_StateEnabled` | Enabled | Aktif |
| `Startup_StateDisabled` | Disabled | Nonaktif |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Perintah: {3} |
| `Startup_Disable` | Disable | Nonaktifkan |
| `Startup_Enable` | Enable | Aktifkan |
| `Startup_Delete` | Delete | Hapus |
| `Startup_OpenLocation` | Open location | Buka lokasi |
| `Startup_OpenFolder` | Open folder | Buka folder |
| `Startup_Loading` | Reading the startup entries | Membaca entri startup |
| `Startup_Empty` | No startup entries found. | Entri startup tidak ditemukan. |
| `Startup_NoMatch` | No entry matches the search. | Tidak ada entri yang cocok dengan pencarian. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Entri ditampilkan: {0}, total: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Entri startup tidak dapat dibaca: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} dinonaktifkan. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} diaktifkan. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} dihapus. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} tidak diubah: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} tidak dihapus: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Tidak dapat menampilkan {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Entri tidak ada di daftar yang terakhir dibaca. Muat ulang daftar. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Layanan hanya ditampilkan di sini. Jendela ini tidak mengubah atau menghapusnya. |
| `Startup_NotChanged` | The entry kept its state. | Entri tetap pada statusnya. |
| `Startup_StateUnknown` | Unknown | Tidak diketahui |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Status tugas tidak dapat dibaca. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Entri masih ada setelah dihapus. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Akses ditolak. Jalankan program sebagai administrator untuk mengubah entri ini. |
| `Startup_NoLocation` | This entry has no place to show. | Entri ini tidak punya lokasi untuk ditampilkan. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Hapus entri startup ini? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} akan dihapus dari komputer. Lokasi: {1}. Tindakan ini tidak dapat dibatalkan. Untuk mempertahankan entri, nonaktifkan saja. |
| `Switch_On` | On | Aktif |
| `Switch_Off` | Off | Nonaktif |

## it (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Gestione avvio |
| `Startup_Title` | Startup manager | Gestione avvio |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programmi, attività pianificate, componenti aggiuntivi del browser e servizi che si avviano da soli. Una voce disattivata resta nel computer e non si avvia. |
| `Startup_Search` | Search startup entries | Cerca voci di avvio |
| `Startup_TypeLabel` | Type | Tipo |
| `Startup_TypeAll` | All types | Tutti i tipi |
| `Startup_TypeStartup` | Startup entry | Voce di avvio |
| `Startup_TypeTask` | Scheduled task | Attività pianificata |
| `Startup_TypeBrowser` | Browser add-on | Componente aggiuntivo del browser |
| `Startup_TypeService` | Service | Servizio |
| `Startup_List` | Startup entries | Voci di avvio |
| `Startup_StateEnabled` | Enabled | Attivata |
| `Startup_StateDisabled` | Disabled | Disattivata |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Comando: {3} |
| `Startup_Disable` | Disable | Disattiva |
| `Startup_Enable` | Enable | Attiva |
| `Startup_Delete` | Delete | Elimina |
| `Startup_OpenLocation` | Open location | Apri percorso |
| `Startup_OpenFolder` | Open folder | Apri cartella |
| `Startup_Loading` | Reading the startup entries | Lettura delle voci di avvio |
| `Startup_Empty` | No startup entries found. | Nessuna voce di avvio trovata. |
| `Startup_NoMatch` | No entry matches the search. | Nessuna voce corrisponde alla ricerca. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Voci mostrate: {0}, totale: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Impossibile leggere le voci di avvio: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} disattivata. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} attivata. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} eliminata. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} non è stata modificata: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} non è stata eliminata: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Impossibile mostrare {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | La voce non è nell'ultimo elenco letto. Ricarica l'elenco. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Un servizio è solo elencato qui. Questa finestra non lo modifica né lo elimina. |
| `Startup_NotChanged` | The entry kept its state. | La voce ha mantenuto il suo stato. |
| `Startup_StateUnknown` | Unknown | Sconosciuto |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Impossibile leggere lo stato dell'attività. |
| `Startup_NotDeleted` | The entry is still there after the delete. | La voce esiste ancora dopo l'eliminazione. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Accesso negato. Esegui il programma come amministratore per modificare questa voce. |
| `Startup_NoLocation` | This entry has no place to show. | Questa voce non ha un percorso da mostrare. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Eliminare questa voce di avvio? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} verrà rimossa dal computer. Percorso: {1}. L'operazione non può essere annullata. Per mantenere la voce, disattivala invece. |
| `Switch_On` | On | On |
| `Switch_Off` | Off | Off |

## ja (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | スタートアップ マネージャー |
| `Startup_Title` | Startup manager | スタートアップ マネージャー |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | 自動的に起動するプログラム、タスク スケジューラのタスク、ブラウザーのアドオン、サービスです。無効にした項目はコンピューターに残り、起動しません。 |
| `Startup_Search` | Search startup entries | スタートアップ項目を検索 |
| `Startup_TypeLabel` | Type | 種類 |
| `Startup_TypeAll` | All types | すべての種類 |
| `Startup_TypeStartup` | Startup entry | スタートアップ項目 |
| `Startup_TypeTask` | Scheduled task | スケジュールされたタスク |
| `Startup_TypeBrowser` | Browser add-on | ブラウザーのアドオン |
| `Startup_TypeService` | Service | サービス |
| `Startup_List` | Startup entries | スタートアップ項目 |
| `Startup_StateEnabled` | Enabled | 有効 |
| `Startup_StateDisabled` | Disabled | 無効 |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}、{1}、{2}。コマンド: {3} |
| `Startup_Disable` | Disable | 無効にする |
| `Startup_Enable` | Enable | 有効にする |
| `Startup_Delete` | Delete | 削除 |
| `Startup_OpenLocation` | Open location | 場所を開く |
| `Startup_OpenFolder` | Open folder | フォルダーを開く |
| `Startup_Loading` | Reading the startup entries | スタートアップ項目を読み取っています |
| `Startup_Empty` | No startup entries found. | スタートアップ項目が見つかりません。 |
| `Startup_NoMatch` | No entry matches the search. | 検索に一致する項目はありません。 |
| `Startup_Count` | Entries shown: {0}, total: {1} | 表示中の項目: {0}、合計: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | スタートアップ項目を読み取れませんでした: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} を無効にしました。 |
| `Startup_StatusEnabled` | Enabled {0}. | {0} を有効にしました。 |
| `Startup_StatusDeleted` | Deleted {0}. | {0} を削除しました。 |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} は変更されませんでした: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} は削除されませんでした: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | {0} を表示できませんでした: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | この項目は最後に読み取った一覧にありません。一覧を再読み込みしてください。 |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | サービスはここに表示されるだけです。このウィンドウではサービスの変更も削除もしません。 |
| `Startup_NotChanged` | The entry kept its state. | 項目の状態は変わりませんでした。 |
| `Startup_StateUnknown` | Unknown | 不明 |
| `Startup_StateNotReadable` | The state of the task cannot be read. | タスクの状態を読み取れません。 |
| `Startup_NotDeleted` | The entry is still there after the delete. | 削除後も項目が残っています。 |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | アクセスが拒否されました。この項目を変更するには、管理者としてプログラムを実行してください。 |
| `Startup_NoLocation` | This entry has no place to show. | この項目には表示できる場所がありません。 |
| `Startup_ConfirmTitle` | Delete this startup entry? | このスタートアップ項目を削除しますか? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} をコンピューターから削除します。場所: {1}。元に戻すことはできません。項目を残すには、代わりに無効にしてください。 |
| `Switch_On` | On | オン |
| `Switch_Off` | Off | オフ |

## ko (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | 시작 관리자 |
| `Startup_Title` | Startup manager | 시작 관리자 |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | 저절로 시작되는 프로그램, 예약된 작업, 브라우저 추가 기능 및 서비스입니다. 사용 안 함으로 설정한 항목은 컴퓨터에 남아 있으며 시작되지 않습니다. |
| `Startup_Search` | Search startup entries | 시작 항목 검색 |
| `Startup_TypeLabel` | Type | 형식 |
| `Startup_TypeAll` | All types | 모든 형식 |
| `Startup_TypeStartup` | Startup entry | 시작 항목 |
| `Startup_TypeTask` | Scheduled task | 예약된 작업 |
| `Startup_TypeBrowser` | Browser add-on | 브라우저 추가 기능 |
| `Startup_TypeService` | Service | 서비스 |
| `Startup_List` | Startup entries | 시작 항목 |
| `Startup_StateEnabled` | Enabled | 사용함 |
| `Startup_StateDisabled` | Disabled | 사용 안 함 |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. 명령: {3} |
| `Startup_Disable` | Disable | 사용 안 함으로 설정 |
| `Startup_Enable` | Enable | 사용함으로 설정 |
| `Startup_Delete` | Delete | 삭제 |
| `Startup_OpenLocation` | Open location | 위치 열기 |
| `Startup_OpenFolder` | Open folder | 폴더 열기 |
| `Startup_Loading` | Reading the startup entries | 시작 항목을 읽는 중 |
| `Startup_Empty` | No startup entries found. | 시작 항목을 찾을 수 없습니다. |
| `Startup_NoMatch` | No entry matches the search. | 검색과 일치하는 항목이 없습니다. |
| `Startup_Count` | Entries shown: {0}, total: {1} | 표시된 항목: {0}, 전체: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | 시작 항목을 읽을 수 없습니다: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0}을(를) 사용 안 함으로 설정했습니다. |
| `Startup_StatusEnabled` | Enabled {0}. | {0}을(를) 사용함으로 설정했습니다. |
| `Startup_StatusDeleted` | Deleted {0}. | {0}을(를) 삭제했습니다. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0}이(가) 변경되지 않았습니다: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0}이(가) 삭제되지 않았습니다: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | {0}을(를) 표시할 수 없습니다: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | 이 항목은 마지막으로 읽은 목록에 없습니다. 목록을 다시 불러오세요. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | 서비스는 여기에 표시만 됩니다. 이 창에서는 서비스를 변경하거나 삭제하지 않습니다. |
| `Startup_NotChanged` | The entry kept its state. | 항목의 상태가 그대로입니다. |
| `Startup_StateUnknown` | Unknown | 알 수 없음 |
| `Startup_StateNotReadable` | The state of the task cannot be read. | 작업의 상태를 읽을 수 없습니다. |
| `Startup_NotDeleted` | The entry is still there after the delete. | 삭제한 후에도 항목이 남아 있습니다. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | 액세스가 거부되었습니다. 이 항목을 변경하려면 프로그램을 관리자 권한으로 실행하세요. |
| `Startup_NoLocation` | This entry has no place to show. | 이 항목에는 표시할 위치가 없습니다. |
| `Startup_ConfirmTitle` | Delete this startup entry? | 이 시작 항목을 삭제할까요? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0}을(를) 컴퓨터에서 제거합니다. 위치: {1}. 이 작업은 되돌릴 수 없습니다. 항목을 남겨 두려면 대신 사용 안 함으로 설정하세요. |
| `Switch_On` | On | 켬 |
| `Switch_Off` | Off | 끔 |

## nl (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Opstartbeheer |
| `Startup_Title` | Startup manager | Opstartbeheer |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programma's, geplande taken, browserinvoegtoepassingen en services die vanzelf starten. Een uitgeschakeld item blijft op de computer staan en start niet. |
| `Startup_Search` | Search startup entries | Opstartitems zoeken |
| `Startup_TypeLabel` | Type | Type |
| `Startup_TypeAll` | All types | Alle typen |
| `Startup_TypeStartup` | Startup entry | Opstartitem |
| `Startup_TypeTask` | Scheduled task | Geplande taak |
| `Startup_TypeBrowser` | Browser add-on | Browserinvoegtoepassing |
| `Startup_TypeService` | Service | Service |
| `Startup_List` | Startup entries | Opstartitems |
| `Startup_StateEnabled` | Enabled | Ingeschakeld |
| `Startup_StateDisabled` | Disabled | Uitgeschakeld |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Opdracht: {3} |
| `Startup_Disable` | Disable | Uitschakelen |
| `Startup_Enable` | Enable | Inschakelen |
| `Startup_Delete` | Delete | Verwijderen |
| `Startup_OpenLocation` | Open location | Locatie openen |
| `Startup_OpenFolder` | Open folder | Map openen |
| `Startup_Loading` | Reading the startup entries | Opstartitems worden gelezen |
| `Startup_Empty` | No startup entries found. | Geen opstartitems gevonden. |
| `Startup_NoMatch` | No entry matches the search. | Geen item komt overeen met de zoekopdracht. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Getoonde items: {0}, totaal: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | De opstartitems konden niet worden gelezen: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} uitgeschakeld. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} ingeschakeld. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} verwijderd. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} is niet gewijzigd: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} is niet verwijderd: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | {0} kon niet worden getoond: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Het item staat niet in de laatst gelezen lijst. Laad de lijst opnieuw. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Een service wordt hier alleen weergegeven. Dit venster wijzigt of verwijdert hem niet. |
| `Startup_NotChanged` | The entry kept its state. | Het item heeft zijn status behouden. |
| `Startup_StateUnknown` | Unknown | Onbekend |
| `Startup_StateNotReadable` | The state of the task cannot be read. | De status van de taak kan niet worden gelezen. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Het item bestaat na het verwijderen nog. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Toegang geweigerd. Voer het programma uit als administrator om dit item te wijzigen. |
| `Startup_NoLocation` | This entry has no place to show. | Dit item heeft geen locatie om te tonen. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Dit opstartitem verwijderen? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} wordt van de computer verwijderd. Locatie: {1}. Dit kan niet ongedaan worden gemaakt. Schakel het item liever uit om het te behouden. |
| `Switch_On` | On | Aan |
| `Switch_Off` | Off | Uit |

## pl (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Menedżer autostartu |
| `Startup_Title` | Startup manager | Menedżer autostartu |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programy, zaplanowane zadania, dodatki przeglądarki i usługi, które uruchamiają się samodzielnie. Wyłączony wpis pozostaje na komputerze i nie uruchamia się. |
| `Startup_Search` | Search startup entries | Szukaj wpisów autostartu |
| `Startup_TypeLabel` | Type | Typ |
| `Startup_TypeAll` | All types | Wszystkie typy |
| `Startup_TypeStartup` | Startup entry | Wpis autostartu |
| `Startup_TypeTask` | Scheduled task | Zaplanowane zadanie |
| `Startup_TypeBrowser` | Browser add-on | Dodatek przeglądarki |
| `Startup_TypeService` | Service | Usługa |
| `Startup_List` | Startup entries | Wpisy autostartu |
| `Startup_StateEnabled` | Enabled | Włączony |
| `Startup_StateDisabled` | Disabled | Wyłączony |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Polecenie: {3} |
| `Startup_Disable` | Disable | Wyłącz |
| `Startup_Enable` | Enable | Włącz |
| `Startup_Delete` | Delete | Usuń |
| `Startup_OpenLocation` | Open location | Otwórz lokalizację |
| `Startup_OpenFolder` | Open folder | Otwórz folder |
| `Startup_Loading` | Reading the startup entries | Odczytywanie wpisów autostartu |
| `Startup_Empty` | No startup entries found. | Nie znaleziono wpisów autostartu. |
| `Startup_NoMatch` | No entry matches the search. | Żaden wpis nie pasuje do wyszukiwania. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Wyświetlone wpisy: {0}, razem: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Nie można odczytać wpisów autostartu: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Wyłączono: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Włączono: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Usunięto: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Nie zmieniono wpisu {0}: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Nie usunięto wpisu {0}: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Nie można wyświetlić wpisu {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Wpisu nie ma na ostatnio odczytanej liście. Wczytaj listę ponownie. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Usługa jest tu tylko wyświetlana. To okno jej nie zmienia ani nie usuwa. |
| `Startup_NotChanged` | The entry kept its state. | Wpis zachował swój stan. |
| `Startup_StateUnknown` | Unknown | Nieznany |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Nie można odczytać stanu zadania. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Wpis nadal istnieje po usunięciu. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Odmowa dostępu. Uruchom program jako administrator, aby zmienić ten wpis. |
| `Startup_NoLocation` | This entry has no place to show. | Ten wpis nie ma lokalizacji do wyświetlenia. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Usunąć ten wpis autostartu? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Wpis {0} zostanie usunięty z komputera. Lokalizacja: {1}. Tej operacji nie można cofnąć. Aby zachować wpis, wyłącz go zamiast tego. |
| `Switch_On` | On | Wł. |
| `Switch_Off` | Off | Wył. |

## pt-BR (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Gerenciador de inicialização |
| `Startup_Title` | Startup manager | Gerenciador de inicialização |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programas, tarefas agendadas, complementos do navegador e serviços que iniciam sozinhos. Uma entrada desativada permanece no computador e não inicia. |
| `Startup_Search` | Search startup entries | Pesquisar entradas de inicialização |
| `Startup_TypeLabel` | Type | Tipo |
| `Startup_TypeAll` | All types | Todos os tipos |
| `Startup_TypeStartup` | Startup entry | Entrada de inicialização |
| `Startup_TypeTask` | Scheduled task | Tarefa agendada |
| `Startup_TypeBrowser` | Browser add-on | Complemento do navegador |
| `Startup_TypeService` | Service | Serviço |
| `Startup_List` | Startup entries | Entradas de inicialização |
| `Startup_StateEnabled` | Enabled | Ativada |
| `Startup_StateDisabled` | Disabled | Desativada |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Comando: {3} |
| `Startup_Disable` | Disable | Desativar |
| `Startup_Enable` | Enable | Ativar |
| `Startup_Delete` | Delete | Excluir |
| `Startup_OpenLocation` | Open location | Abrir local |
| `Startup_OpenFolder` | Open folder | Abrir pasta |
| `Startup_Loading` | Reading the startup entries | Lendo as entradas de inicialização |
| `Startup_Empty` | No startup entries found. | Nenhuma entrada de inicialização encontrada. |
| `Startup_NoMatch` | No entry matches the search. | Nenhuma entrada corresponde à pesquisa. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Entradas exibidas: {0}, total: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Não foi possível ler as entradas de inicialização: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} desativada. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} ativada. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} excluída. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} não foi alterada: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} não foi excluída: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Não foi possível mostrar {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | A entrada não está na última lista lida. Recarregue a lista. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Um serviço é apenas listado aqui. Esta janela não o altera nem o exclui. |
| `Startup_NotChanged` | The entry kept its state. | A entrada manteve o seu estado. |
| `Startup_StateUnknown` | Unknown | Desconhecido |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Não foi possível ler o estado da tarefa. |
| `Startup_NotDeleted` | The entry is still there after the delete. | A entrada ainda existe após a exclusão. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Acesso negado. Execute o programa como administrador para alterar esta entrada. |
| `Startup_NoLocation` | This entry has no place to show. | Esta entrada não tem local para mostrar. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Excluir esta entrada de inicialização? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} será removida do computador. Local: {1}. Isso não pode ser desfeito. Para manter a entrada, desative-a em vez disso. |
| `Switch_On` | On | Ativado |
| `Switch_Off` | Off | Desativado |

## pt (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Gestor de arranque |
| `Startup_Title` | Startup manager | Gestor de arranque |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programas, tarefas agendadas, extensões do navegador e serviços que arrancam sozinhos. Uma entrada desativada permanece no computador e não arranca. |
| `Startup_Search` | Search startup entries | Pesquisar entradas de arranque |
| `Startup_TypeLabel` | Type | Tipo |
| `Startup_TypeAll` | All types | Todos os tipos |
| `Startup_TypeStartup` | Startup entry | Entrada de arranque |
| `Startup_TypeTask` | Scheduled task | Tarefa agendada |
| `Startup_TypeBrowser` | Browser add-on | Extensão do navegador |
| `Startup_TypeService` | Service | Serviço |
| `Startup_List` | Startup entries | Entradas de arranque |
| `Startup_StateEnabled` | Enabled | Ativada |
| `Startup_StateDisabled` | Disabled | Desativada |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Comando: {3} |
| `Startup_Disable` | Disable | Desativar |
| `Startup_Enable` | Enable | Ativar |
| `Startup_Delete` | Delete | Eliminar |
| `Startup_OpenLocation` | Open location | Abrir localização |
| `Startup_OpenFolder` | Open folder | Abrir pasta |
| `Startup_Loading` | Reading the startup entries | A ler as entradas de arranque |
| `Startup_Empty` | No startup entries found. | Não foram encontradas entradas de arranque. |
| `Startup_NoMatch` | No entry matches the search. | Nenhuma entrada corresponde à pesquisa. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Entradas apresentadas: {0}, total: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Não foi possível ler as entradas de arranque: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} desativada. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} ativada. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} eliminada. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} não foi alterada: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} não foi eliminada: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Não foi possível mostrar {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | A entrada não está na última lista lida. Recarregue a lista. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Um serviço é apenas listado aqui. Esta janela não o altera nem o elimina. |
| `Startup_NotChanged` | The entry kept its state. | A entrada manteve o seu estado. |
| `Startup_StateUnknown` | Unknown | Desconhecido |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Não foi possível ler o estado da tarefa. |
| `Startup_NotDeleted` | The entry is still there after the delete. | A entrada ainda existe após a eliminação. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Acesso negado. Execute o programa como administrador para alterar esta entrada. |
| `Startup_NoLocation` | This entry has no place to show. | Esta entrada não tem localização para mostrar. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Eliminar esta entrada de arranque? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} será removida do computador. Localização: {1}. Isto não pode ser anulado. Para manter a entrada, desative-a em vez disso. |
| `Switch_On` | On | Ativado |
| `Switch_Off` | Off | Desativado |

## ru (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Диспетчер автозагрузки |
| `Startup_Title` | Startup manager | Диспетчер автозагрузки |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Программы, запланированные задачи, расширения браузера и службы, которые запускаются сами. Отключённая запись остаётся на компьютере и не запускается. |
| `Startup_Search` | Search startup entries | Поиск записей автозагрузки |
| `Startup_TypeLabel` | Type | Тип |
| `Startup_TypeAll` | All types | Все типы |
| `Startup_TypeStartup` | Startup entry | Запись автозагрузки |
| `Startup_TypeTask` | Scheduled task | Запланированная задача |
| `Startup_TypeBrowser` | Browser add-on | Расширение браузера |
| `Startup_TypeService` | Service | Служба |
| `Startup_List` | Startup entries | Записи автозагрузки |
| `Startup_StateEnabled` | Enabled | Включена |
| `Startup_StateDisabled` | Disabled | Отключена |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Команда: {3} |
| `Startup_Disable` | Disable | Отключить |
| `Startup_Enable` | Enable | Включить |
| `Startup_Delete` | Delete | Удалить |
| `Startup_OpenLocation` | Open location | Открыть расположение |
| `Startup_OpenFolder` | Open folder | Открыть папку |
| `Startup_Loading` | Reading the startup entries | Чтение записей автозагрузки |
| `Startup_Empty` | No startup entries found. | Записи автозагрузки не найдены. |
| `Startup_NoMatch` | No entry matches the search. | Нет записей, подходящих под поиск. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Показано записей: {0}, всего: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Не удалось прочитать записи автозагрузки: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Отключена запись: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Включена запись: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Удалена запись: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Запись {0} не изменена: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Запись {0} не удалена: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Не удалось показать {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Записи нет в последнем прочитанном списке. Обновите список. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Служба здесь только показана. Это окно не изменяет и не удаляет её. |
| `Startup_NotChanged` | The entry kept its state. | Запись сохранила своё состояние. |
| `Startup_StateUnknown` | Unknown | Неизвестно |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Не удалось прочитать состояние задачи. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Запись осталась после удаления. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Отказано в доступе. Запустите программу от имени администратора, чтобы изменить эту запись. |
| `Startup_NoLocation` | This entry has no place to show. | У этой записи нет расположения для показа. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Удалить эту запись автозагрузки? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Запись {0} будет удалена с компьютера. Расположение: {1}. Это действие нельзя отменить. Чтобы сохранить запись, отключите её. |
| `Switch_On` | On | Вкл. |
| `Switch_Off` | Off | Откл. |

## sl (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Upravitelj zagona |
| `Startup_Title` | Startup manager | Upravitelj zagona |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Programi, načrtovana opravila, razširitve brskalnika in storitve, ki se zaženejo sami. Onemogočen vnos ostane v računalniku in se ne zažene. |
| `Startup_Search` | Search startup entries | Iskanje vnosov zagona |
| `Startup_TypeLabel` | Type | Vrsta |
| `Startup_TypeAll` | All types | Vse vrste |
| `Startup_TypeStartup` | Startup entry | Vnos zagona |
| `Startup_TypeTask` | Scheduled task | Načrtovano opravilo |
| `Startup_TypeBrowser` | Browser add-on | Razširitev brskalnika |
| `Startup_TypeService` | Service | Storitev |
| `Startup_List` | Startup entries | Vnosi zagona |
| `Startup_StateEnabled` | Enabled | Omogočeno |
| `Startup_StateDisabled` | Disabled | Onemogočeno |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Ukaz: {3} |
| `Startup_Disable` | Disable | Onemogoči |
| `Startup_Enable` | Enable | Omogoči |
| `Startup_Delete` | Delete | Izbriši |
| `Startup_OpenLocation` | Open location | Odpri mesto |
| `Startup_OpenFolder` | Open folder | Odpri mapo |
| `Startup_Loading` | Reading the startup entries | Branje vnosov zagona |
| `Startup_Empty` | No startup entries found. | Vnosov zagona ni. |
| `Startup_NoMatch` | No entry matches the search. | Nobenega vnosa ni, ki bi ustrezal iskanju. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Prikazani vnosi: {0}, skupaj: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Vnosov zagona ni bilo mogoče prebrati: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Onemogočeno: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Omogočeno: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Izbrisano: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Vnos {0} ni bil spremenjen: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Vnos {0} ni bil izbrisan: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Vnosa {0} ni bilo mogoče prikazati: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Vnosa ni na zadnjem prebranem seznamu. Znova naložite seznam. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Storitev je tu samo navedena. To okno je ne spreminja in ne briše. |
| `Startup_NotChanged` | The entry kept its state. | Vnos je obdržal svoje stanje. |
| `Startup_StateUnknown` | Unknown | Neznano |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Stanja opravila ni mogoče prebrati. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Vnos po brisanju še vedno obstaja. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Dostop zavrnjen. Za spremembo tega vnosa zaženite program kot skrbnik. |
| `Startup_NoLocation` | This entry has no place to show. | Ta vnos nima mesta, ki bi ga bilo mogoče prikazati. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Izbrisati ta vnos zagona? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Vnos {0} bo odstranjen iz računalnika. Mesto: {1}. Tega ni mogoče razveljaviti. Če želite vnos obdržati, ga raje onemogočite. |
| `Switch_On` | On | Vklop |
| `Switch_Off` | Off | Izklop |

## sv (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Startprogramhanterare |
| `Startup_Title` | Startup manager | Startprogramhanterare |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Program, schemalagda aktiviteter, webbläsartillägg och tjänster som startar av sig själva. En inaktiverad post finns kvar på datorn men startar inte. |
| `Startup_Search` | Search startup entries | Sök bland startposter |
| `Startup_TypeLabel` | Type | Typ |
| `Startup_TypeAll` | All types | Alla typer |
| `Startup_TypeStartup` | Startup entry | Startpost |
| `Startup_TypeTask` | Scheduled task | Schemalagd aktivitet |
| `Startup_TypeBrowser` | Browser add-on | Webbläsartillägg |
| `Startup_TypeService` | Service | Tjänst |
| `Startup_List` | Startup entries | Startposter |
| `Startup_StateEnabled` | Enabled | Aktiverad |
| `Startup_StateDisabled` | Disabled | Inaktiverad |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Kommando: {3} |
| `Startup_Disable` | Disable | Inaktivera |
| `Startup_Enable` | Enable | Aktivera |
| `Startup_Delete` | Delete | Ta bort |
| `Startup_OpenLocation` | Open location | Öppna plats |
| `Startup_OpenFolder` | Open folder | Öppna mapp |
| `Startup_Loading` | Reading the startup entries | Läser startposterna |
| `Startup_Empty` | No startup entries found. | Inga startposter hittades. |
| `Startup_NoMatch` | No entry matches the search. | Ingen post matchar sökningen. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Visade poster: {0}, totalt: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Startposterna kunde inte läsas: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} inaktiverad. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} aktiverad. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} borttagen. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} ändrades inte: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} togs inte bort: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Det gick inte att visa {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Posten finns inte i den senast lästa listan. Läs in listan igen. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | En tjänst visas bara i listan. Det här fönstret varken ändrar eller tar bort den. |
| `Startup_NotChanged` | The entry kept its state. | Posten behöll sitt tillstånd. |
| `Startup_StateUnknown` | Unknown | Okänd |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Aktivitetens status kan inte läsas. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Posten finns kvar efter borttagningen. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Åtkomst nekad. Kör programmet som administratör för att ändra den här posten. |
| `Startup_NoLocation` | This entry has no place to show. | Den här posten har ingen plats att visa. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Ta bort den här startposten? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} tas bort från datorn. Plats: {1}. Det går inte att ångra. Om du vill behålla posten kan du inaktivera den i stället. |
| `Switch_On` | On | På |
| `Switch_Off` | Off | Av |

## tr (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Başlangıç yöneticisi |
| `Startup_Title` | Startup manager | Başlangıç yöneticisi |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Kendiliğinden başlayan programlar, zamanlanmış görevler, tarayıcı eklentileri ve hizmetler. Devre dışı bırakılan öğe bilgisayarda kalır ve başlamaz. |
| `Startup_Search` | Search startup entries | Başlangıç öğelerinde ara |
| `Startup_TypeLabel` | Type | Tür |
| `Startup_TypeAll` | All types | Tüm türler |
| `Startup_TypeStartup` | Startup entry | Başlangıç öğesi |
| `Startup_TypeTask` | Scheduled task | Zamanlanmış görev |
| `Startup_TypeBrowser` | Browser add-on | Tarayıcı eklentisi |
| `Startup_TypeService` | Service | Hizmet |
| `Startup_List` | Startup entries | Başlangıç öğeleri |
| `Startup_StateEnabled` | Enabled | Etkin |
| `Startup_StateDisabled` | Disabled | Devre dışı |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Komut: {3} |
| `Startup_Disable` | Disable | Devre dışı bırak |
| `Startup_Enable` | Enable | Etkinleştir |
| `Startup_Delete` | Delete | Sil |
| `Startup_OpenLocation` | Open location | Konumu aç |
| `Startup_OpenFolder` | Open folder | Klasörü aç |
| `Startup_Loading` | Reading the startup entries | Başlangıç öğeleri okunuyor |
| `Startup_Empty` | No startup entries found. | Başlangıç öğesi bulunamadı. |
| `Startup_NoMatch` | No entry matches the search. | Aramayla eşleşen öğe yok. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Gösterilen öğe: {0}, toplam: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Başlangıç öğeleri okunamadı: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | {0} devre dışı bırakıldı. |
| `Startup_StatusEnabled` | Enabled {0}. | {0} etkinleştirildi. |
| `Startup_StatusDeleted` | Deleted {0}. | {0} silindi. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} değiştirilmedi: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} silinmedi: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | {0} gösterilemedi: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Öğe en son okunan listede yok. Listeyi yeniden yükleyin. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Hizmet burada yalnızca listelenir. Bu pencere onu değiştirmez veya silmez. |
| `Startup_NotChanged` | The entry kept its state. | Öğe durumunu korudu. |
| `Startup_StateUnknown` | Unknown | Bilinmiyor |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Görevin durumu okunamıyor. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Silindikten sonra öğe hâlâ duruyor. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Erişim engellendi. Bu öğeyi değiştirmek için programı yönetici olarak çalıştırın. |
| `Startup_NoLocation` | This entry has no place to show. | Bu öğenin gösterilecek bir konumu yok. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Bu başlangıç öğesi silinsin mi? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} bilgisayardan kaldırılacak. Konum: {1}. Bu işlem geri alınamaz. Öğeyi korumak için bunun yerine devre dışı bırakın. |
| `Switch_On` | On | Açık |
| `Switch_Off` | Off | Kapalı |

## uk (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Диспетчер автозапуску |
| `Startup_Title` | Startup manager | Диспетчер автозапуску |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Програми, заплановані завдання, розширення браузера та служби, які запускаються самі. Вимкнений запис залишається на комп'ютері й не запускається. |
| `Startup_Search` | Search startup entries | Пошук записів автозапуску |
| `Startup_TypeLabel` | Type | Тип |
| `Startup_TypeAll` | All types | Усі типи |
| `Startup_TypeStartup` | Startup entry | Запис автозапуску |
| `Startup_TypeTask` | Scheduled task | Заплановане завдання |
| `Startup_TypeBrowser` | Browser add-on | Розширення браузера |
| `Startup_TypeService` | Service | Служба |
| `Startup_List` | Startup entries | Записи автозапуску |
| `Startup_StateEnabled` | Enabled | Увімкнено |
| `Startup_StateDisabled` | Disabled | Вимкнено |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Команда: {3} |
| `Startup_Disable` | Disable | Вимкнути |
| `Startup_Enable` | Enable | Увімкнути |
| `Startup_Delete` | Delete | Видалити |
| `Startup_OpenLocation` | Open location | Відкрити розташування |
| `Startup_OpenFolder` | Open folder | Відкрити папку |
| `Startup_Loading` | Reading the startup entries | Читання записів автозапуску |
| `Startup_Empty` | No startup entries found. | Записів автозапуску не знайдено. |
| `Startup_NoMatch` | No entry matches the search. | Жоден запис не відповідає пошуку. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Показано записів: {0}, усього: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Не вдалося прочитати записи автозапуску: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Вимкнено запис: {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Увімкнено запис: {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Видалено запис: {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | Запис {0} не змінено: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | Запис {0} не видалено: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Не вдалося показати {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Запису немає в останньому прочитаному списку. Оновіть список. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Службу тут лише показано. Це вікно не змінює і не видаляє її. |
| `Startup_NotChanged` | The entry kept its state. | Запис зберіг свій стан. |
| `Startup_StateUnknown` | Unknown | Невідомо |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Не вдалося прочитати стан завдання. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Запис залишився після видалення. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | У доступі відмовлено. Запустіть програму від імені адміністратора, щоб змінити цей запис. |
| `Startup_NoLocation` | This entry has no place to show. | Цей запис не має розташування для показу. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Видалити цей запис автозапуску? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | Запис {0} буде видалено з комп'ютера. Розташування: {1}. Цю дію не можна скасувати. Щоб зберегти запис, вимкніть його. |
| `Switch_On` | On | Увімк. |
| `Switch_Off` | Off | Вимк. |

## vi (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | Trình quản lý khởi động |
| `Startup_Title` | Startup manager | Trình quản lý khởi động |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | Chương trình, tác vụ đã lên lịch, tiện ích trình duyệt và dịch vụ tự khởi động. Mục bị tắt vẫn nằm trên máy tính và không khởi động. |
| `Startup_Search` | Search startup entries | Tìm mục khởi động |
| `Startup_TypeLabel` | Type | Loại |
| `Startup_TypeAll` | All types | Tất cả loại |
| `Startup_TypeStartup` | Startup entry | Mục khởi động |
| `Startup_TypeTask` | Scheduled task | Tác vụ đã lên lịch |
| `Startup_TypeBrowser` | Browser add-on | Tiện ích trình duyệt |
| `Startup_TypeService` | Service | Dịch vụ |
| `Startup_List` | Startup entries | Mục khởi động |
| `Startup_StateEnabled` | Enabled | Đã bật |
| `Startup_StateDisabled` | Disabled | Đã tắt |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}, {1}, {2}. Lệnh: {3} |
| `Startup_Disable` | Disable | Tắt |
| `Startup_Enable` | Enable | Bật |
| `Startup_Delete` | Delete | Xóa |
| `Startup_OpenLocation` | Open location | Mở vị trí |
| `Startup_OpenFolder` | Open folder | Mở thư mục |
| `Startup_Loading` | Reading the startup entries | Đang đọc các mục khởi động |
| `Startup_Empty` | No startup entries found. | Không tìm thấy mục khởi động nào. |
| `Startup_NoMatch` | No entry matches the search. | Không có mục nào khớp với tìm kiếm. |
| `Startup_Count` | Entries shown: {0}, total: {1} | Số mục hiển thị: {0}, tổng: {1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | Không thể đọc các mục khởi động: {0} |
| `Startup_StatusDisabled` | Disabled {0}. | Đã tắt {0}. |
| `Startup_StatusEnabled` | Enabled {0}. | Đã bật {0}. |
| `Startup_StatusDeleted` | Deleted {0}. | Đã xóa {0}. |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} không được thay đổi: {1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} không được xóa: {1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | Không thể hiển thị {0}: {1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | Mục không có trong danh sách được đọc gần nhất. Hãy tải lại danh sách. |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | Dịch vụ chỉ được liệt kê ở đây. Cửa sổ này không thay đổi hoặc xóa dịch vụ. |
| `Startup_NotChanged` | The entry kept its state. | Mục vẫn giữ trạng thái của nó. |
| `Startup_StateUnknown` | Unknown | Không rõ |
| `Startup_StateNotReadable` | The state of the task cannot be read. | Không đọc được trạng thái của tác vụ. |
| `Startup_NotDeleted` | The entry is still there after the delete. | Mục vẫn còn sau khi xóa. |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | Bị từ chối truy cập. Hãy chạy chương trình với quyền quản trị viên để thay đổi mục này. |
| `Startup_NoLocation` | This entry has no place to show. | Mục này không có vị trí để hiển thị. |
| `Startup_ConfirmTitle` | Delete this startup entry? | Xóa mục khởi động này? |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} sẽ bị gỡ khỏi máy tính. Vị trí: {1}. Không thể hoàn tác. Để giữ lại mục, hãy tắt nó thay vì xóa. |
| `Switch_On` | On | Bật |
| `Switch_Off` | Off | Tắt |

## zh-Hans (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | 启动管理器 |
| `Startup_Title` | Startup manager | 启动管理器 |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | 自行启动的程序、计划任务、浏览器加载项和服务。已禁用的条目会保留在计算机上，但不会启动。 |
| `Startup_Search` | Search startup entries | 搜索启动条目 |
| `Startup_TypeLabel` | Type | 类型 |
| `Startup_TypeAll` | All types | 所有类型 |
| `Startup_TypeStartup` | Startup entry | 启动条目 |
| `Startup_TypeTask` | Scheduled task | 计划任务 |
| `Startup_TypeBrowser` | Browser add-on | 浏览器加载项 |
| `Startup_TypeService` | Service | 服务 |
| `Startup_List` | Startup entries | 启动条目 |
| `Startup_StateEnabled` | Enabled | 已启用 |
| `Startup_StateDisabled` | Disabled | 已禁用 |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}，{1}，{2}。命令：{3} |
| `Startup_Disable` | Disable | 禁用 |
| `Startup_Enable` | Enable | 启用 |
| `Startup_Delete` | Delete | 删除 |
| `Startup_OpenLocation` | Open location | 打开位置 |
| `Startup_OpenFolder` | Open folder | 打开文件夹 |
| `Startup_Loading` | Reading the startup entries | 正在读取启动条目 |
| `Startup_Empty` | No startup entries found. | 未找到启动条目。 |
| `Startup_NoMatch` | No entry matches the search. | 没有与搜索匹配的条目。 |
| `Startup_Count` | Entries shown: {0}, total: {1} | 显示的条目：{0}，总数：{1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | 无法读取启动条目：{0} |
| `Startup_StatusDisabled` | Disabled {0}. | 已禁用 {0}。 |
| `Startup_StatusEnabled` | Enabled {0}. | 已启用 {0}。 |
| `Startup_StatusDeleted` | Deleted {0}. | 已删除 {0}。 |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} 未更改：{1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} 未删除：{1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | 无法显示 {0}：{1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | 该条目不在上次读取的列表中。请重新加载列表。 |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | 服务在此处仅作列出。此窗口不会更改或删除服务。 |
| `Startup_NotChanged` | The entry kept its state. | 该条目保持原有状态。 |
| `Startup_StateUnknown` | Unknown | 未知 |
| `Startup_StateNotReadable` | The state of the task cannot be read. | 无法读取任务的状态。 |
| `Startup_NotDeleted` | The entry is still there after the delete. | 删除后该条目仍然存在。 |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | 访问被拒绝。请以管理员身份运行程序以更改此条目。 |
| `Startup_NoLocation` | This entry has no place to show. | 此条目没有可显示的位置。 |
| `Startup_ConfirmTitle` | Delete this startup entry? | 要删除此启动条目吗？ |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} 将从计算机中删除。位置：{1}。此操作无法撤消。若要保留该条目，请改为禁用它。 |
| `Switch_On` | On | 开 |
| `Switch_Off` | Off | 关 |

## zh-Hant (startup manager)

| Key | English | Current text |
|---|---|---|
| `Command_StartupManager` | Startup manager | 啟動管理員 |
| `Startup_Title` | Startup manager | 啟動管理員 |
| `Startup_Lead` | Programs, scheduled tasks, browser add-ons and services that start on their own. A disabled entry stays on the computer and does not start. | 會自行啟動的程式、排程工作、瀏覽器附加元件和服務。已停用的項目會保留在電腦上，但不會啟動。 |
| `Startup_Search` | Search startup entries | 搜尋啟動項目 |
| `Startup_TypeLabel` | Type | 類型 |
| `Startup_TypeAll` | All types | 所有類型 |
| `Startup_TypeStartup` | Startup entry | 啟動項目 |
| `Startup_TypeTask` | Scheduled task | 排程工作 |
| `Startup_TypeBrowser` | Browser add-on | 瀏覽器附加元件 |
| `Startup_TypeService` | Service | 服務 |
| `Startup_List` | Startup entries | 啟動項目 |
| `Startup_StateEnabled` | Enabled | 已啟用 |
| `Startup_StateDisabled` | Disabled | 已停用 |
| `Startup_RowName` | {0}, {1}, {2}. Command: {3} | {0}，{1}，{2}。命令：{3} |
| `Startup_Disable` | Disable | 停用 |
| `Startup_Enable` | Enable | 啟用 |
| `Startup_Delete` | Delete | 刪除 |
| `Startup_OpenLocation` | Open location | 開啟位置 |
| `Startup_OpenFolder` | Open folder | 開啟資料夾 |
| `Startup_Loading` | Reading the startup entries | 正在讀取啟動項目 |
| `Startup_Empty` | No startup entries found. | 找不到啟動項目。 |
| `Startup_NoMatch` | No entry matches the search. | 沒有符合搜尋的項目。 |
| `Startup_Count` | Entries shown: {0}, total: {1} | 顯示的項目：{0}，總數：{1} |
| `Startup_LoadFailed` | The startup entries could not be read: {0} | 無法讀取啟動項目：{0} |
| `Startup_StatusDisabled` | Disabled {0}. | 已停用 {0}。 |
| `Startup_StatusEnabled` | Enabled {0}. | 已啟用 {0}。 |
| `Startup_StatusDeleted` | Deleted {0}. | 已刪除 {0}。 |
| `Startup_ChangeFailed` | {0} was not changed: {1} | {0} 未變更：{1} |
| `Startup_DeleteFailed` | {0} was not deleted: {1} | {0} 未刪除：{1} |
| `Startup_OpenFailed` | Could not show {0}: {1} | 無法顯示 {0}：{1} |
| `Startup_Gone` | The entry is not in the last list that was read. Reload the list. | 此項目不在上次讀取的清單中。請重新載入清單。 |
| `Startup_ServiceReadOnly` | A service is only listed here. This window does not change or delete it. | 服務在此處僅列出。此視窗不會變更或刪除服務。 |
| `Startup_NotChanged` | The entry kept its state. | 此項目維持原有狀態。 |
| `Startup_StateUnknown` | Unknown | 未知 |
| `Startup_StateNotReadable` | The state of the task cannot be read. | 無法讀取工作的狀態。 |
| `Startup_NotDeleted` | The entry is still there after the delete. | 刪除後該項目仍然存在。 |
| `Startup_AccessDenied` | Access is denied. Run the program as an administrator to change this entry. | 存取被拒。請以系統管理員身分執行程式以變更此項目。 |
| `Startup_NoLocation` | This entry has no place to show. | 此項目沒有可顯示的位置。 |
| `Startup_ConfirmTitle` | Delete this startup entry? | 要刪除此啟動項目嗎？ |
| `Startup_ConfirmBody` | {0} will be removed from the computer. Location: {1}. This cannot be undone. To keep the entry, disable it instead. | {0} 將從電腦中移除。位置：{1}。此動作無法復原。若要保留該項目，請改為停用它。 |
| `Switch_On` | On | 開啟 |
| `Switch_Off` | Off | 關閉 |

# Audit 3: the texts of Easy mode

The 16 texts of Easy mode (upstream request 183). They are machine translations (decision D-29). Check first: that Uninstall reads as the removal of a program and not as a deletion of files, that the text "You cannot undo this" is kept in the confirmation, and that "leftover files" uses the term of the same language in the rest of the window (the key `Flow_LeftoversTitle`).

## ar (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | الوضع السهل |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | عرض قائمة بسيطة ببرامجك. أوقف تشغيله لرؤية كل الأدوات والإعدادات. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | يعرض الوضع السهل قائمة بسيطة بالبرامج ومربع بحث واحدًا وزر إلغاء تثبيت واحدًا. |
| `Easy_SuggestionName` | Offer of Easy mode | عرض الوضع السهل |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | جديد هنا؟ يعرض الوضع السهل قائمة بسيطة ببرامجك وزر إلغاء تثبيت واحدًا. يمكنك إيقافه في أي وقت. |
| `Easy_SuggestionAccept` | Use Easy mode | استخدام الوضع السهل |
| `Easy_SuggestionDecline` | No, thanks | لا، شكرًا |
| `Easy_ConfirmTitle` | Uninstall these programs? | هل تريد إلغاء تثبيت هذه البرامج؟ |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | سيؤدي هذا إلى إزالة البرامج الموجودة في القائمة من جهاز الكمبيوتر. لا يمكنك التراجع عن ذلك. لا تتم إزالة البرنامج الذي يتم تخطيه. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | لإلغاء التثبيت: {0}. بدون تغيير: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | تمت الإزالة: {0}. لم تتم الإزالة: {1}. |
| `Easy_CleanUp` | Also remove leftover files | إزالة الملفات المتبقية أيضًا |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | يبحث البحث عن الملفات التي تركتها البرامج المُزالة. ترى القائمة وتؤكد قبل حذف أي شيء. |
| `Easy_LeftoversTitle` | Remove leftover files? | هل تريد إزالة الملفات المتبقية؟ |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | تركت البرامج التي أزلتها هذه الملفات. من المرجح جدًا أنها تخص تلك البرامج. أزلها لتوفير مساحة، أو احتفظ بها. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | لا يعرض الوضع السهل ملفات أخرى قد تخص البرامج: {0}. |

## cs (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Jednoduchý režim |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Zobrazí přehledný seznam vašich programů. Vypněte jej, chcete-li zobrazit všechny nástroje a nastavení. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Jednoduchý režim zobrazuje přehledný seznam programů, jedno pole pro hledání a jedno tlačítko Odinstalovat. |
| `Easy_SuggestionName` | Offer of Easy mode | Nabídka jednoduchého režimu |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Jste tu poprvé? Jednoduchý režim zobrazuje přehledný seznam vašich programů a jedno tlačítko Odinstalovat. Můžete jej kdykoli vypnout. |
| `Easy_SuggestionAccept` | Use Easy mode | Použít jednoduchý režim |
| `Easy_SuggestionDecline` | No, thanks | Ne, děkuji |
| `Easy_ConfirmTitle` | Uninstall these programs? | Odinstalovat tyto programy? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Tímto se programy v seznamu odeberou z počítače. Tuto akci nelze vrátit zpět. Přeskočený program se neodebere. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | K odinstalaci: {0}. Beze změny: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Odebráno: {0}. Neodebráno: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Odebrat také zbývající soubory |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Hledání najde soubory, které odebrané programy zanechaly. Seznam uvidíte a před smazáním čehokoli jej potvrdíte. |
| `Easy_LeftoversTitle` | Remove leftover files? | Odebrat zbývající soubory? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Tyto soubory zanechaly programy, které jste odebrali. Velmi pravděpodobně k těmto programům patří. Odeberte je, abyste uvolnili místo, nebo je ponechte. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Jednoduchý režim nezobrazuje další soubory, které mohou patřit k programům: {0}. |

## de (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Einfacher Modus |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Zeigt eine übersichtliche Liste Ihrer Programme. Schalten Sie ihn aus, um alle Werkzeuge und Einstellungen zu sehen. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Der einfache Modus zeigt eine übersichtliche Programmliste, ein Suchfeld und eine Schaltfläche „Deinstallieren“. |
| `Easy_SuggestionName` | Offer of Easy mode | Angebot des einfachen Modus |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Neu hier? Der einfache Modus zeigt eine übersichtliche Liste Ihrer Programme und eine Schaltfläche „Deinstallieren“. Sie können ihn jederzeit ausschalten. |
| `Easy_SuggestionAccept` | Use Easy mode | Einfachen Modus verwenden |
| `Easy_SuggestionDecline` | No, thanks | Nein, danke |
| `Easy_ConfirmTitle` | Uninstall these programs? | Diese Programme deinstallieren? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Dadurch werden die Programme in der Liste von Ihrem Computer entfernt. Dies kann nicht rückgängig gemacht werden. Ein übersprungenes Programm wird nicht entfernt. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Zu deinstallieren: {0}. Unverändert: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Entfernt: {0}. Nicht entfernt: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Auch übrig gebliebene Dateien entfernen |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Eine Suche findet Dateien, die die entfernten Programme zurückgelassen haben. Sie sehen die Liste und bestätigen, bevor etwas gelöscht wird. |
| `Easy_LeftoversTitle` | Remove leftover files? | Übrig gebliebene Dateien entfernen? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Diese Dateien wurden von den entfernten Programmen zurückgelassen. Sie gehören sehr wahrscheinlich zu diesen Programmen. Entfernen Sie sie, um Platz zu schaffen, oder behalten Sie sie. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Der einfache Modus zeigt weitere Dateien nicht an, die zu den Programmen gehören könnten: {0}. |

## el (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Απλή λειτουργία |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Εμφανίζει μια απλή λίστα με τα προγράμματά σας. Απενεργοποιήστε την για να δείτε όλα τα εργαλεία και τις ρυθμίσεις. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Η απλή λειτουργία εμφανίζει μια απλή λίστα προγραμμάτων, ένα πλαίσιο αναζήτησης και ένα κουμπί Απεγκατάσταση. |
| `Easy_SuggestionName` | Offer of Easy mode | Πρόταση απλής λειτουργίας |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Είστε νέος εδώ; Η απλή λειτουργία εμφανίζει μια απλή λίστα με τα προγράμματά σας και ένα κουμπί Απεγκατάσταση. Μπορείτε να την απενεργοποιήσετε οποιαδήποτε στιγμή. |
| `Easy_SuggestionAccept` | Use Easy mode | Χρήση απλής λειτουργίας |
| `Easy_SuggestionDecline` | No, thanks | Όχι, ευχαριστώ |
| `Easy_ConfirmTitle` | Uninstall these programs? | Να απεγκατασταθούν αυτά τα προγράμματα; |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Αυτό αφαιρεί τα προγράμματα της λίστας από τον υπολογιστή σας. Δεν μπορείτε να το αναιρέσετε. Ένα πρόγραμμα που παραλείπεται δεν αφαιρείται. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Προς απεγκατάσταση: {0}. Χωρίς αλλαγή: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Αφαιρέθηκαν: {0}. Δεν αφαιρέθηκαν: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Αφαίρεση και των αρχείων που έμειναν |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Μια αναζήτηση βρίσκει αρχεία που άφησαν πίσω τους τα προγράμματα που αφαιρέθηκαν. Βλέπετε τη λίστα και επιβεβαιώνετε πριν διαγραφεί οτιδήποτε. |
| `Easy_LeftoversTitle` | Remove leftover files? | Να αφαιρεθούν τα αρχεία που έμειναν; |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Αυτά τα αρχεία έμειναν από τα προγράμματα που αφαιρέσατε. Πολύ πιθανόν ανήκουν σε αυτά τα προγράμματα. Αφαιρέστε τα για να ελευθερώσετε χώρο ή κρατήστε τα. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Η απλή λειτουργία δεν εμφανίζει άλλα αρχεία που μπορεί να ανήκουν στα προγράμματα: {0}. |

## es (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Modo fácil |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Muestra una lista sencilla de sus programas. Desactívelo para ver todas las herramientas y la configuración. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | El modo fácil muestra una lista sencilla de programas, un cuadro de búsqueda y un botón Desinstalar. |
| `Easy_SuggestionName` | Offer of Easy mode | Oferta del modo fácil |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | ¿Es nuevo aquí? El modo fácil muestra una lista sencilla de sus programas y un botón Desinstalar. Puede desactivarlo en cualquier momento. |
| `Easy_SuggestionAccept` | Use Easy mode | Usar el modo fácil |
| `Easy_SuggestionDecline` | No, thanks | No, gracias |
| `Easy_ConfirmTitle` | Uninstall these programs? | ¿Desinstalar estos programas? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Esto quita de su equipo los programas de la lista. No se puede deshacer. Un programa omitido no se quita. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Para desinstalar: {0}. Sin cambios: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Quitados: {0}. No quitados: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Quitar también los archivos sobrantes |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Una búsqueda encuentra los archivos que dejaron los programas quitados. Verá la lista y confirmará antes de que se elimine nada. |
| `Easy_LeftoversTitle` | Remove leftover files? | ¿Quitar los archivos sobrantes? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Los programas que quitó dejaron estos archivos. Es muy probable que pertenezcan a esos programas. Quítelos para liberar espacio o consérvelos. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | El modo fácil no muestra otros archivos que podrían pertenecer a los programas: {0}. |

## fr (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Mode facile |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Affiche une liste simple de vos programmes. Désactivez-le pour voir tous les outils et paramètres. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Le mode facile affiche une liste simple de programmes, une zone de recherche et un bouton Désinstaller. |
| `Easy_SuggestionName` | Offer of Easy mode | Proposition du mode facile |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Nouveau ici ? Le mode facile affiche une liste simple de vos programmes et un bouton Désinstaller. Vous pouvez le désactiver à tout moment. |
| `Easy_SuggestionAccept` | Use Easy mode | Utiliser le mode facile |
| `Easy_SuggestionDecline` | No, thanks | Non, merci |
| `Easy_ConfirmTitle` | Uninstall these programs? | Désinstaller ces programmes ? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Cette action supprime de votre ordinateur les programmes de la liste. Vous ne pouvez pas l’annuler. Un programme ignoré n’est pas supprimé. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | À désinstaller : {0}. Laissés tels quels : {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Supprimés : {0}. Non supprimés : {1}. |
| `Easy_CleanUp` | Also remove leftover files | Supprimer aussi les fichiers restants |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Une recherche trouve les fichiers que les programmes supprimés ont laissés. Vous voyez la liste et vous confirmez avant toute suppression. |
| `Easy_LeftoversTitle` | Remove leftover files? | Supprimer les fichiers restants ? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Ces fichiers ont été laissés par les programmes que vous avez supprimés. Ils appartiennent très probablement à ces programmes. Supprimez-les pour libérer de l’espace, ou conservez-les. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Le mode facile n’affiche pas d’autres fichiers qui appartiennent peut-être aux programmes : {0}. |

## hu (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Egyszerű mód |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | A programok egyszerű listáját mutatja. Kapcsolja ki, ha az összes eszközt és beállítást látni szeretné. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Az egyszerű mód a programok egyszerű listáját, egy keresőmezőt és egy Eltávolítás gombot mutat. |
| `Easy_SuggestionName` | Offer of Easy mode | Az egyszerű mód felajánlása |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Új felhasználó? Az egyszerű mód a programok egyszerű listáját és egy Eltávolítás gombot mutat. Bármikor kikapcsolhatja. |
| `Easy_SuggestionAccept` | Use Easy mode | Egyszerű mód használata |
| `Easy_SuggestionDecline` | No, thanks | Nem, köszönöm |
| `Easy_ConfirmTitle` | Uninstall these programs? | Eltávolítja ezeket a programokat? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Ez eltávolítja a lista programjait a számítógépről. Ez nem vonható vissza. A kihagyott programot nem távolítja el. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Eltávolítandó: {0}. Változatlan: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Eltávolítva: {0}. Nem távolítva el: {1}. |
| `Easy_CleanUp` | Also remove leftover files | A megmaradt fájlok eltávolítása is |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Egy keresés megtalálja azokat a fájlokat, amelyeket az eltávolított programok hagytak hátra. Látja a listát, és megerősíti, mielőtt bármit töröl. |
| `Easy_LeftoversTitle` | Remove leftover files? | Eltávolítja a megmaradt fájlokat? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Ezeket a fájlokat az eltávolított programok hagyták hátra. Nagy valószínűséggel ezekhez a programokhoz tartoznak. Távolítsa el őket a hely felszabadításához, vagy tartsa meg őket. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Az egyszerű mód nem mutat további fájlokat, amelyek a programokhoz tartozhatnak: {0}. |

## id (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Mode mudah |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Menampilkan daftar program Anda yang sederhana. Matikan untuk melihat semua alat dan pengaturan. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Mode mudah menampilkan daftar program yang sederhana, satu kotak pencarian, dan satu tombol Hapus instalasi. |
| `Easy_SuggestionName` | Offer of Easy mode | Tawaran mode mudah |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Baru di sini? Mode mudah menampilkan daftar program Anda yang sederhana dan satu tombol Hapus instalasi. Anda dapat mematikannya kapan saja. |
| `Easy_SuggestionAccept` | Use Easy mode | Gunakan mode mudah |
| `Easy_SuggestionDecline` | No, thanks | Tidak, terima kasih |
| `Easy_ConfirmTitle` | Uninstall these programs? | Hapus instalasi program ini? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Tindakan ini menghapus program dalam daftar dari komputer Anda. Anda tidak dapat membatalkannya. Program yang dilewati tidak dihapus. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Akan dihapus: {0}. Tidak diubah: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Dihapus: {0}. Tidak dihapus: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Hapus juga sisa file |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Pencarian menemukan file yang ditinggalkan oleh program yang dihapus. Anda melihat daftarnya dan mengonfirmasi sebelum apa pun dihapus. |
| `Easy_LeftoversTitle` | Remove leftover files? | Hapus sisa file? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | File ini ditinggalkan oleh program yang Anda hapus. File ini sangat mungkin milik program tersebut. Hapus untuk mengosongkan ruang, atau simpan. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Mode mudah tidak menampilkan file lain yang mungkin milik program: {0}. |

## it (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Modalità semplice |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Mostra un elenco semplice dei programmi. Disattivala per vedere tutti gli strumenti e le impostazioni. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | La modalità semplice mostra un elenco semplice di programmi, una casella di ricerca e un pulsante Disinstalla. |
| `Easy_SuggestionName` | Offer of Easy mode | Proposta della modalità semplice |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Nuovo qui? La modalità semplice mostra un elenco semplice dei programmi e un pulsante Disinstalla. Puoi disattivarla in qualsiasi momento. |
| `Easy_SuggestionAccept` | Use Easy mode | Usa la modalità semplice |
| `Easy_SuggestionDecline` | No, thanks | No, grazie |
| `Easy_ConfirmTitle` | Uninstall these programs? | Disinstallare questi programmi? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Questa azione rimuove dal computer i programmi dell’elenco. Non può essere annullata. Un programma ignorato non viene rimosso. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Da disinstallare: {0}. Lasciati invariati: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Rimossi: {0}. Non rimossi: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Rimuovi anche i file residui |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Una ricerca trova i file lasciati dai programmi rimossi. Vedi l’elenco e confermi prima che venga eliminato qualcosa. |
| `Easy_LeftoversTitle` | Remove leftover files? | Rimuovere i file residui? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Questi file sono stati lasciati dai programmi rimossi. Con ogni probabilità appartengono a quei programmi. Rimuovili per liberare spazio, oppure conservali. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | La modalità semplice non mostra altri file che potrebbero appartenere ai programmi: {0}. |

## ja (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | かんたんモード |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | プログラムのわかりやすい一覧を表示します。すべてのツールと設定を表示するには、オフにします。 |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | かんたんモードでは、プログラムの一覧、検索ボックス1つ、「アンインストール」ボタン1つを表示します。 |
| `Easy_SuggestionName` | Offer of Easy mode | かんたんモードのご案内 |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | 初めてですか？かんたんモードでは、プログラムのわかりやすい一覧と「アンインストール」ボタン1つを表示します。いつでもオフにできます。 |
| `Easy_SuggestionAccept` | Use Easy mode | かんたんモードを使う |
| `Easy_SuggestionDecline` | No, thanks | いいえ |
| `Easy_ConfirmTitle` | Uninstall these programs? | これらのプログラムをアンインストールしますか？ |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | 一覧のプログラムをコンピューターから削除します。この操作は元に戻せません。スキップされたプログラムは削除されません。 |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | アンインストール対象: {0} 件。変更なし: {1} 件。 |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | 削除済み: {0} 件。未削除: {1} 件。 |
| `Easy_CleanUp` | Also remove leftover files | 残ったファイルも削除する |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | 削除したプログラムが残したファイルを検索します。何かを削除する前に、一覧を確認して承認します。 |
| `Easy_LeftoversTitle` | Remove leftover files? | 残ったファイルを削除しますか？ |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | これらのファイルは、削除したプログラムが残したものです。これらのプログラムのファイルである可能性が非常に高いです。空き容量を増やすには削除し、残す場合はそのままにします。 |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | かんたんモードでは、プログラムのものである可能性があるほかのファイルは表示されません: {0} 件。 |

## ko (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | 쉬운 모드 |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | 프로그램의 간단한 목록을 표시합니다. 모든 도구와 설정을 보려면 끕니다. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | 쉬운 모드는 프로그램의 간단한 목록, 검색 상자 하나, 제거 단추 하나를 표시합니다. |
| `Easy_SuggestionName` | Offer of Easy mode | 쉬운 모드 안내 |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | 처음이세요? 쉬운 모드는 프로그램의 간단한 목록과 제거 단추 하나를 표시합니다. 언제든지 끌 수 있습니다. |
| `Easy_SuggestionAccept` | Use Easy mode | 쉬운 모드 사용 |
| `Easy_SuggestionDecline` | No, thanks | 아니요 |
| `Easy_ConfirmTitle` | Uninstall these programs? | 이 프로그램을 제거하시겠습니까? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | 목록의 프로그램을 컴퓨터에서 제거합니다. 되돌릴 수 없습니다. 건너뛴 프로그램은 제거되지 않습니다. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | 제거 예정: {0}개. 변경 없음: {1}개. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | 제거됨: {0}개. 제거되지 않음: {1}개. |
| `Easy_CleanUp` | Also remove leftover files | 남은 파일도 제거 |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | 제거된 프로그램이 남긴 파일을 검색합니다. 무엇이든 삭제하기 전에 목록을 보고 확인합니다. |
| `Easy_LeftoversTitle` | Remove leftover files? | 남은 파일을 제거하시겠습니까? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | 이 파일은 제거한 프로그램이 남긴 것입니다. 이 프로그램의 파일일 가능성이 매우 높습니다. 공간을 확보하려면 제거하고, 아니면 그대로 둡니다. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | 쉬운 모드에서는 프로그램의 파일일 수 있는 다른 파일이 표시되지 않습니다: {0}개. |

## nl (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Eenvoudige modus |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Toont een overzichtelijke lijst van uw programma's. Schakel de modus uit om alle hulpmiddelen en instellingen te zien. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | De eenvoudige modus toont een overzichtelijke lijst met programma's, één zoekvak en één knop De-installeren. |
| `Easy_SuggestionName` | Offer of Easy mode | Aanbod van de eenvoudige modus |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Nieuw hier? De eenvoudige modus toont een overzichtelijke lijst van uw programma's en één knop De-installeren. U kunt de modus op elk moment uitschakelen. |
| `Easy_SuggestionAccept` | Use Easy mode | Eenvoudige modus gebruiken |
| `Easy_SuggestionDecline` | No, thanks | Nee, bedankt |
| `Easy_ConfirmTitle` | Uninstall these programs? | Deze programma's de-installeren? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Hiermee worden de programma's in de lijst van uw computer verwijderd. U kunt dit niet ongedaan maken. Een overgeslagen programma wordt niet verwijderd. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Te de-installeren: {0}. Ongewijzigd: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Verwijderd: {0}. Niet verwijderd: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Ook overgebleven bestanden verwijderen |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Een zoekactie vindt bestanden die de verwijderde programma's hebben achtergelaten. U ziet de lijst en bevestigt voordat er iets wordt verwijderd. |
| `Easy_LeftoversTitle` | Remove leftover files? | Overgebleven bestanden verwijderen? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Deze bestanden zijn achtergelaten door de programma's die u hebt verwijderd. Ze horen zeer waarschijnlijk bij die programma's. Verwijder ze om ruimte vrij te maken, of bewaar ze. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | De eenvoudige modus toont geen andere bestanden die mogelijk bij de programma's horen: {0}. |

## pl (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Tryb prosty |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Pokazuje prostą listę programów. Wyłącz go, aby zobaczyć wszystkie narzędzia i ustawienia. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Tryb prosty pokazuje prostą listę programów, jedno pole wyszukiwania i jeden przycisk Odinstaluj. |
| `Easy_SuggestionName` | Offer of Easy mode | Propozycja trybu prostego |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Jesteś tu nowy? Tryb prosty pokazuje prostą listę programów i jeden przycisk Odinstaluj. Możesz go wyłączyć w dowolnej chwili. |
| `Easy_SuggestionAccept` | Use Easy mode | Użyj trybu prostego |
| `Easy_SuggestionDecline` | No, thanks | Nie, dziękuję |
| `Easy_ConfirmTitle` | Uninstall these programs? | Odinstalować te programy? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | To usuwa programy z listy z komputera. Nie można tego cofnąć. Pominięty program nie jest usuwany. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Do odinstalowania: {0}. Bez zmian: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Usunięto: {0}. Nie usunięto: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Usuń także pozostałe pliki |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Wyszukiwanie znajduje pliki pozostawione przez usunięte programy. Zobaczysz listę i potwierdzisz, zanim cokolwiek zostanie usunięte. |
| `Easy_LeftoversTitle` | Remove leftover files? | Usunąć pozostałe pliki? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Te pliki pozostawiły programy, które usunięto. Bardzo prawdopodobnie należą do tych programów. Usuń je, aby zwolnić miejsce, albo je zachowaj. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Tryb prosty nie pokazuje innych plików, które mogą należeć do programów: {0}. |

## pt-BR (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Modo fácil |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Mostra uma lista simples dos seus programas. Desative para ver todas as ferramentas e configurações. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | O modo fácil mostra uma lista simples de programas, uma caixa de pesquisa e um botão Desinstalar. |
| `Easy_SuggestionName` | Offer of Easy mode | Oferta do modo fácil |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | É novo por aqui? O modo fácil mostra uma lista simples dos seus programas e um botão Desinstalar. Você pode desativá-lo a qualquer momento. |
| `Easy_SuggestionAccept` | Use Easy mode | Usar o modo fácil |
| `Easy_SuggestionDecline` | No, thanks | Não, obrigado |
| `Easy_ConfirmTitle` | Uninstall these programs? | Desinstalar estes programas? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Isso remove do seu computador os programas da lista. Não é possível desfazer. Um programa ignorado não é removido. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Para desinstalar: {0}. Sem alteração: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Removidos: {0}. Não removidos: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Remover também os arquivos restantes |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Uma pesquisa encontra os arquivos que os programas removidos deixaram. Você vê a lista e confirma antes de qualquer exclusão. |
| `Easy_LeftoversTitle` | Remove leftover files? | Remover os arquivos restantes? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Estes arquivos foram deixados pelos programas que você removeu. Muito provavelmente eles pertencem a esses programas. Remova-os para liberar espaço ou mantenha-os. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | O modo fácil não mostra outros arquivos que podem pertencer aos programas: {0}. |

## pt (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Modo fácil |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Mostra uma lista simples dos seus programas. Desative para ver todas as ferramentas e definições. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | O modo fácil mostra uma lista simples de programas, uma caixa de pesquisa e um botão Desinstalar. |
| `Easy_SuggestionName` | Offer of Easy mode | Oferta do modo fácil |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | É novo por aqui? O modo fácil mostra uma lista simples dos seus programas e um botão Desinstalar. Pode desativá-lo em qualquer altura. |
| `Easy_SuggestionAccept` | Use Easy mode | Utilizar o modo fácil |
| `Easy_SuggestionDecline` | No, thanks | Não, obrigado |
| `Easy_ConfirmTitle` | Uninstall these programs? | Desinstalar estes programas? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Isto remove do seu computador os programas da lista. Não é possível anular. Um programa ignorado não é removido. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Para desinstalar: {0}. Sem alteração: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Removidos: {0}. Não removidos: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Remover também os ficheiros restantes |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Uma pesquisa encontra os ficheiros que os programas removidos deixaram. Vê a lista e confirma antes de eliminar o que quer que seja. |
| `Easy_LeftoversTitle` | Remove leftover files? | Remover os ficheiros restantes? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Estes ficheiros foram deixados pelos programas que removeu. Muito provavelmente pertencem a esses programas. Remova-os para libertar espaço ou mantenha-os. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | O modo fácil não mostra outros ficheiros que podem pertencer aos programas: {0}. |

## ru (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Простой режим |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Показывает простой список ваших программ. Отключите его, чтобы увидеть все инструменты и параметры. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Простой режим показывает простой список программ, одно поле поиска и одну кнопку «Удалить». |
| `Easy_SuggestionName` | Offer of Easy mode | Предложение простого режима |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Вы здесь впервые? Простой режим показывает простой список ваших программ и одну кнопку «Удалить». Его можно отключить в любое время. |
| `Easy_SuggestionAccept` | Use Easy mode | Использовать простой режим |
| `Easy_SuggestionDecline` | No, thanks | Нет, спасибо |
| `Easy_ConfirmTitle` | Uninstall these programs? | Удалить эти программы? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Программы из списка будут удалены с компьютера. Это действие нельзя отменить. Пропущенная программа не удаляется. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | К удалению: {0}. Без изменений: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Удалено: {0}. Не удалено: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Также удалить оставшиеся файлы |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Поиск находит файлы, оставленные удалёнными программами. Вы видите список и подтверждаете, прежде чем что-либо будет удалено. |
| `Easy_LeftoversTitle` | Remove leftover files? | Удалить оставшиеся файлы? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Эти файлы оставили программы, которые вы удалили. Очень вероятно, что они принадлежат этим программам. Удалите их, чтобы освободить место, или оставьте. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Простой режим не показывает другие файлы, которые могут принадлежать программам: {0}. |

## sl (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Preprosti način |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Prikaže preprost seznam vaših programov. Izklopite ga, če želite videti vsa orodja in nastavitve. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Preprosti način prikaže preprost seznam programov, eno iskalno polje in en gumb Odstrani. |
| `Easy_SuggestionName` | Offer of Easy mode | Ponudba preprostega načina |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Ste tu novi? Preprosti način prikaže preprost seznam vaših programov in en gumb Odstrani. Izklopite ga lahko kadar koli. |
| `Easy_SuggestionAccept` | Use Easy mode | Uporabi preprosti način |
| `Easy_SuggestionDecline` | No, thanks | Ne, hvala |
| `Easy_ConfirmTitle` | Uninstall these programs? | Želite odstraniti te programe? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | S tem odstranite programe s seznama iz računalnika. Tega ni mogoče razveljaviti. Preskočen program ni odstranjen. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Za odstranitev: {0}. Brez sprememb: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Odstranjeno: {0}. Ni odstranjeno: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Odstrani tudi preostale datoteke |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Iskanje najde datoteke, ki so jih pustili odstranjeni programi. Seznam si ogledate in potrdite, preden se karkoli izbriše. |
| `Easy_LeftoversTitle` | Remove leftover files? | Želite odstraniti preostale datoteke? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Te datoteke so pustili programi, ki ste jih odstranili. Zelo verjetno pripadajo tem programom. Odstranite jih, da sprostite prostor, ali jih obdržite. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Preprosti način ne prikaže drugih datotek, ki morda pripadajo programom: {0}. |

## sv (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Enkelt läge |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Visar en enkel lista över dina program. Stäng av det för att se alla verktyg och inställningar. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Enkelt läge visar en enkel lista över program, en sökruta och en Avinstallera-knapp. |
| `Easy_SuggestionName` | Offer of Easy mode | Erbjudande om enkelt läge |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Ny här? Enkelt läge visar en enkel lista över dina program och en Avinstallera-knapp. Du kan stänga av det när som helst. |
| `Easy_SuggestionAccept` | Use Easy mode | Använd enkelt läge |
| `Easy_SuggestionDecline` | No, thanks | Nej tack |
| `Easy_ConfirmTitle` | Uninstall these programs? | Avinstallera de här programmen? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Det här tar bort programmen i listan från datorn. Du kan inte ångra det. Ett program som hoppas över tas inte bort. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Att avinstallera: {0}. Lämnas som de är: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Borttagna: {0}. Inte borttagna: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Ta även bort kvarlämnade filer |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | En sökning hittar filer som de borttagna programmen lämnade kvar. Du ser listan och bekräftar innan något tas bort. |
| `Easy_LeftoversTitle` | Remove leftover files? | Ta bort kvarlämnade filer? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Dessa filer lämnades kvar av programmen som du tog bort. De hör mycket troligt till de programmen. Ta bort dem för att frigöra utrymme, eller behåll dem. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Enkelt läge visar inte andra filer som kan höra till programmen: {0}. |

## tr (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Kolay mod |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Programlarınızın sade bir listesini gösterir. Tüm araçları ve ayarları görmek için kapatın. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Kolay mod; programların sade bir listesini, bir arama kutusunu ve bir Kaldır düğmesini gösterir. |
| `Easy_SuggestionName` | Offer of Easy mode | Kolay mod önerisi |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Burada yeni misiniz? Kolay mod, programlarınızın sade bir listesini ve bir Kaldır düğmesini gösterir. İstediğiniz zaman kapatabilirsiniz. |
| `Easy_SuggestionAccept` | Use Easy mode | Kolay modu kullan |
| `Easy_SuggestionDecline` | No, thanks | Hayır, teşekkürler |
| `Easy_ConfirmTitle` | Uninstall these programs? | Bu programlar kaldırılsın mı? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Bu işlem, listedeki programları bilgisayarınızdan kaldırır. Geri alınamaz. Atlanan program kaldırılmaz. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Kaldırılacak: {0}. Dokunulmayacak: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Kaldırılan: {0}. Kaldırılmayan: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Kalan dosyaları da kaldır |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Bir arama, kaldırılan programların geride bıraktığı dosyaları bulur. Listeyi görürsünüz ve hiçbir şey silinmeden önce onaylarsınız. |
| `Easy_LeftoversTitle` | Remove leftover files? | Kalan dosyalar kaldırılsın mı? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Bu dosyaları, kaldırdığınız programlar geride bıraktı. Büyük olasılıkla bu programlara aittirler. Yer açmak için kaldırın veya saklayın. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Kolay mod, programlara ait olabilecek diğer dosyaları göstermez: {0}. |

## uk (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Простий режим |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Показує простий список ваших програм. Вимкніть його, щоб побачити всі інструменти та параметри. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Простий режим показує простий список програм, одне поле пошуку та одну кнопку «Видалити». |
| `Easy_SuggestionName` | Offer of Easy mode | Пропозиція простого режиму |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Ви тут уперше? Простий режим показує простий список ваших програм і одну кнопку «Видалити». Його можна вимкнути в будь-який час. |
| `Easy_SuggestionAccept` | Use Easy mode | Використовувати простий режим |
| `Easy_SuggestionDecline` | No, thanks | Ні, дякую |
| `Easy_ConfirmTitle` | Uninstall these programs? | Видалити ці програми? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Програми зі списку буде видалено з комп’ютера. Цю дію не можна скасувати. Пропущену програму не видаляють. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | До видалення: {0}. Без змін: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Видалено: {0}. Не видалено: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Також видалити залишені файли |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Пошук знаходить файли, які залишили видалені програми. Ви бачите список і підтверджуєте, перш ніж щось буде видалено. |
| `Easy_LeftoversTitle` | Remove leftover files? | Видалити залишені файли? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Ці файли залишили програми, які ви видалили. Дуже ймовірно, що вони належать цим програмам. Видаліть їх, щоб звільнити місце, або залиште. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Простий режим не показує інші файли, які можуть належати програмам: {0}. |

## vi (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | Chế độ đơn giản |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | Hiển thị danh sách chương trình đơn giản. Hãy tắt để xem tất cả công cụ và cài đặt. |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | Chế độ đơn giản hiển thị danh sách chương trình đơn giản, một ô tìm kiếm và một nút Gỡ cài đặt. |
| `Easy_SuggestionName` | Offer of Easy mode | Đề xuất chế độ đơn giản |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | Bạn mới dùng? Chế độ đơn giản hiển thị danh sách chương trình đơn giản và một nút Gỡ cài đặt. Bạn có thể tắt bất cứ lúc nào. |
| `Easy_SuggestionAccept` | Use Easy mode | Dùng chế độ đơn giản |
| `Easy_SuggestionDecline` | No, thanks | Không, cảm ơn |
| `Easy_ConfirmTitle` | Uninstall these programs? | Gỡ cài đặt các chương trình này? |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | Thao tác này gỡ các chương trình trong danh sách khỏi máy tính của bạn. Bạn không thể hoàn tác. Chương trình bị bỏ qua sẽ không bị gỡ. |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | Sẽ gỡ cài đặt: {0}. Giữ nguyên: {1}. |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | Đã gỡ: {0}. Chưa gỡ: {1}. |
| `Easy_CleanUp` | Also remove leftover files | Xóa cả các tệp còn sót |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | Một lượt tìm kiếm sẽ tìm các tệp mà chương trình đã gỡ để lại. Bạn xem danh sách và xác nhận trước khi xóa bất cứ thứ gì. |
| `Easy_LeftoversTitle` | Remove leftover files? | Xóa các tệp còn sót? |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | Các tệp này do những chương trình bạn đã gỡ để lại. Rất có thể chúng thuộc về những chương trình đó. Hãy xóa để giải phóng dung lượng, hoặc giữ lại. |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | Chế độ đơn giản không hiển thị các tệp khác có thể thuộc về các chương trình: {0}. |

## zh-Hans (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | 简易模式 |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | 显示简洁的程序列表。关闭后可查看所有工具和设置。 |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | 简易模式显示简洁的程序列表、一个搜索框和一个“卸载”按钮。 |
| `Easy_SuggestionName` | Offer of Easy mode | 简易模式提示 |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | 初次使用？简易模式显示简洁的程序列表和一个“卸载”按钮。你可以随时关闭它。 |
| `Easy_SuggestionAccept` | Use Easy mode | 使用简易模式 |
| `Easy_SuggestionDecline` | No, thanks | 不用了 |
| `Easy_ConfirmTitle` | Uninstall these programs? | 要卸载这些程序吗？ |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | 这会从你的计算机中删除列表中的程序。此操作无法撤销。已跳过的程序不会被删除。 |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | 将卸载：{0} 个。保持不变：{1} 个。 |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | 已删除：{0} 个。未删除：{1} 个。 |
| `Easy_CleanUp` | Also remove leftover files | 同时删除残留文件 |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | 搜索会找出已删除程序留下的文件。你会看到列表，并在删除任何内容之前确认。 |
| `Easy_LeftoversTitle` | Remove leftover files? | 要删除残留文件吗？ |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | 这些文件是你删除的程序留下的。它们很可能属于这些程序。删除它们可释放空间，也可以保留。 |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | 简易模式不显示可能属于这些程序的其他文件：{0} 个。 |

## zh-Hant (Easy mode)

| Key | English | Current text |
|---|---|---|
| `Command_EasyMode` | Easy mode | 簡易模式 |
| `Command_EasyModeTooltip` | Show a plain list of your programs. Turn it off to see all tools and settings. | 顯示簡潔的程式清單。關閉後可查看所有工具和設定。 |
| `Easy_SettingHint` | Easy mode shows a plain list of programs, one search box and one Uninstall button. | 簡易模式會顯示簡潔的程式清單、一個搜尋方塊和一個「解除安裝」按鈕。 |
| `Easy_SuggestionName` | Offer of Easy mode | 簡易模式提示 |
| `Easy_SuggestionText` | New here? Easy mode shows a plain list of your programs and one Uninstall button. You can turn it off at any time. | 第一次使用？簡易模式會顯示簡潔的程式清單和一個「解除安裝」按鈕。您可以隨時關閉。 |
| `Easy_SuggestionAccept` | Use Easy mode | 使用簡易模式 |
| `Easy_SuggestionDecline` | No, thanks | 不用了 |
| `Easy_ConfirmTitle` | Uninstall these programs? | 要解除安裝這些程式嗎？ |
| `Easy_ConfirmIntro` | This removes the programs in the list from your computer. You cannot undo this. A program that is skipped is not removed. | 這會從您的電腦移除清單中的程式。此動作無法復原。已略過的程式不會被移除。 |
| `Easy_Summary` | To uninstall: {0}. Left alone: {1}. | 將解除安裝：{0} 個。維持不變：{1} 個。 |
| `Easy_RunSummary` | Removed: {0}. Not removed: {1}. | 已移除：{0} 個。未移除：{1} 個。 |
| `Easy_CleanUp` | Also remove leftover files | 同時移除殘留檔案 |
| `Easy_CleanUpHint` | A search finds files that the removed programs left behind. You see the list and confirm before anything is deleted. | 搜尋會找出已移除程式留下的檔案。您會看到清單，並在刪除任何內容之前確認。 |
| `Easy_LeftoversTitle` | Remove leftover files? | 要移除殘留檔案嗎？ |
| `Easy_LeftoversIntro` | These files were left behind by the programs you removed. They very likely belong to those programs. Remove them to free space, or keep them. | 這些檔案是您移除的程式留下的。它們很可能屬於這些程式。移除它們可釋出空間，也可以保留。 |
| `Easy_LeftoversHidden` | Easy mode does not show other files that might belong to the programs: {0}. | 簡易模式不會顯示可能屬於這些程式的其他檔案：{0} 個。 |
