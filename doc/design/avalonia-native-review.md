# Native review checklist: the 40 most important texts per language

This page is for a volunteer who reads one language. The texts are machine translations that an independent back-translation audit checked (see the Language row in [avalonia-parity.md](avalonia-parity.md)). Read the 40 texts of your language, the 5 density texts and the 14 icon size and link texts at the end of this page, compare each with the English text, and send a correction as a pull request or an issue (see `source/BCU.Avalonia/README.md`, "Languages").

These lists are not complete. The texts of the startup manager, the command dialogs (Properties, Modify, MsiExec, Help, About, the lookup of applications), the advanced filter and the columns dialog are not in them. The files `source/BCU.Avalonia/Properties/Strings.<language>.resx` hold every text.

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
| `Density_Comfortable` | Comfortable | Lega |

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

These 14 texts belong to the icon size setting of the settings pane and to the optional columns Support link and Update link of the list (the two column names, the four menu commands, the three status texts, the setting label with its tooltip, and the three sizes). Check them in the same way as the texts above. A size name must be one short word, because the combo box shows it as its value. The texts are machine translations (D-29).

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
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 一覧に表示するアプリケーションのアイコンのサイズです。一覧は選択にすぐ従います。 |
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
| `Appearance_IconSizeTooltip` | The size of the application icon in the list. The list follows the choice at once. | 목록에 표시되는 응용 프로그램 아이콘의 크기입니다. 목록은 선택을 바로 따릅니다. |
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
