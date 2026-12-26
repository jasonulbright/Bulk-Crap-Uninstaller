/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.Linq;
using Klocman.Extensions;

namespace UninstallTools.Uninstaller
{
    /// <summary>Why an action on one application does not start.</summary>
    public enum SingleEntryActionProblem
    {
        None = 0,

        /// <summary>The action needs one application. None or more than one is selected.</summary>
        NotSingleEntry,

        /// <summary>The application is protected and the protection is on.</summary>
        ProtectedEntry,

        /// <summary>The application has no command that modifies it.</summary>
        ModifyCommandMissing,

        /// <summary>The application has no product code for MsiExec.</summary>
        MsiGuidMissing
    }

    /// <summary>
    ///     The checks before an action that runs on one application: modify, and a run of MsiExec. A user
    ///     interface shows its own text for each problem.
    /// </summary>
    public static class SingleEntryActions
    {
        /// <summary>The check before <see cref="UninstallManager.Modify" />.</summary>
        /// <param name="selected">The application when the check finds no problem, or when the problem is about it.</param>
        public static SingleEntryActionProblem CheckModify(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers,
            bool protectionDisabled, out ApplicationUninstallerEntry selected)
        {
            var problem = CheckSingle(selectedUninstallers, protectionDisabled, out selected);
            if (problem != SingleEntryActionProblem.None)
                return problem;

            return string.IsNullOrEmpty(selected.ModifyPath)
                ? SingleEntryActionProblem.ModifyCommandMissing
                : SingleEntryActionProblem.None;
        }

        /// <summary>The check before <see cref="UninstallManager.UninstallUsingMsi" />.</summary>
        /// <param name="selected">The application when the check finds no problem, or when the problem is about it.</param>
        public static SingleEntryActionProblem CheckMsi(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers,
            bool protectionDisabled, out ApplicationUninstallerEntry selected)
        {
            var problem = CheckSingle(selectedUninstallers, protectionDisabled, out selected);
            if (problem != SingleEntryActionProblem.None)
                return problem;

            return selected.BundleProviderKey.IsEmpty()
                ? SingleEntryActionProblem.MsiGuidMissing
                : SingleEntryActionProblem.None;
        }

        /// <summary>
        ///     The command line that <see cref="UninstallManager.UninstallUsingMsi" /> starts for the application.
        ///     Empty when the application has no product code.
        /// </summary>
        public static string GetMsiCommandLine(ApplicationUninstallerEntry entry, MsiUninstallModes mode)
        {
            return UninstallManager.GetMsiString(entry.BundleProviderKey, mode);
        }

        private static SingleEntryActionProblem CheckSingle(IEnumerable<ApplicationUninstallerEntry> selectedUninstallers,
            bool protectionDisabled, out ApplicationUninstallerEntry selected)
        {
            selected = null;
            var results = selectedUninstallers.Take(2).ToList();

            if (results.Count != 1)
                return SingleEntryActionProblem.NotSingleEntry;

            selected = results.First();

            if (!protectionDisabled && selected.IsProtected)
                return SingleEntryActionProblem.ProtectedEntry;

            return SingleEntryActionProblem.None;
        }
    }
}
