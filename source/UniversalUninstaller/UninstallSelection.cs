using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Klocman.Forms;
using Klocman.IO;
using Klocman.Tools;
using UniversalUninstaller.Properties;

namespace UniversalUninstaller
{
    public sealed partial class UninstallSelection : Form
    {
        private readonly string _reportPath;

        public UninstallSelection(DirectoryInfo target, string reportPath = null)
        {
            _reportPath = reportPath;
            InitializeComponent();
            targetList1.Populate(target);

            try
            {
                Icon = ProcessTools.GetIconFromEntryExe();
            }
            catch (Exception ex)
            {
                /* Fall back to a low quality icon */
                var handle = Resources.icon.GetHicon();
                Icon = DrawingTools.CreateOwnedIconFromHandle(handle);

                Console.WriteLine(ex);
                Klocman.LogWriter.WriteMessageToLog(ex.ToString());
            }

            Text = string.Format(Localisation.UninstallSelection_Title, target.Name);
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            IReadOnlyList<DeleteFailure> failures = Array.Empty<DeleteFailure>();
            var ex = LoadingDialog.ShowDialog(this, Localisation.UninstallSelection_DeleteProgress_Title,
                _ => failures = Program.DeleteItems(targetList1.GetItemsToDelete().ToList()));

            if (ex != null)
            {
                Console.WriteLine(ex);
                Klocman.LogWriter.WriteMessageToLog(ex.ToString());
                MessageBox.Show(string.Format(Localisation.UninstallSelection_DeleteFailed_Unexpected, ex.Message),
                    Localisation.UninstallSelection_DeleteProgress_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);

                DeleteFailed = true;
            }
            else if (Program.ReportFailures(failures, _reportPath, Console.Out))
            {
                MessageBox.Show(Program.BuildFailureMessage(failures), Localisation.UninstallSelection_DeleteProgress_FailedTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                DeleteFailed = true;
            }

            Close();
        }

        public bool WasCancelled { get; private set; }
        public bool DeleteFailed { get; private set; }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            WasCancelled = true;
            Close();
        }
    }
}
