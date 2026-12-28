/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using UninstallTools.Properties;

namespace UninstallTools.Junk.Confidence
{
    /// <summary>
    /// Universal confidence pieces
    /// </summary>
    public static class ConfidenceRecords
    {
        public static readonly ConfidenceRecord CompanyNameDidNotMatch = new(-2, Localisation.ConfidencePart_CompanyNameDidNotMatch);

        public static readonly ConfidenceRecord CompanyNameMatch = new(4, Localisation.ConfidencePart_CompanyNameMatch);

        public static readonly ConfidenceRecord AllSubdirsMatched = new(4, Localisation.ConfidencePart_AllSubdirsMatched);

        public static readonly ConfidenceRecord DirectoryStillUsed = new(-7, Localisation.ConfidencePart_DirectoryStillUsed);

        public static readonly ConfidenceRecord ExplicitConnection = new(4, Localisation.ConfidencePart_ExplicitConnection);

        /// <summary>
        /// Applied together with the removal of the explicit connection when one search returns an implausible number of items.
        /// </summary>
        public static readonly ConfidenceRecord TooManyMatches = new(-4, Localisation.ConfidencePart_TooManyMatches);

        /// <summary>
        /// The folder is named after the uninstall key of the application and holds its setup files.
        /// </summary>
        public static readonly ConfidenceRecord FolderNamedAfterUninstallKey = new(4, Localisation.ConfidencePart_FolderNamedAfterUninstallKey);

        /// <summary>
        /// Every action of the scheduled task starts a program inside the trusted install location of the application.
        /// </summary>
        public static readonly ConfidenceRecord ScheduledTaskStartsProgramOfApplication = new(2, Localisation.ConfidencePart_ScheduledTaskStartsProgramOfApplication);

        /// <summary>
        /// The scheduled task only works in a folder of the application. Its program is somewhere else, so the item stays questionable.
        /// </summary>
        public static readonly ConfidenceRecord ScheduledTaskWorkingDirectoryOnly = new(1, Localisation.ConfidencePart_ScheduledTaskWorkingDirectoryOnly);

        /// <summary>
        /// Marks the folder that Squirrel made for the application. The merged level of such an item is limited to Good.
        /// </summary>
        public static readonly ConfidenceRecord SquirrelApplicationFolder = new(0, Localisation.ConfidencePart_SquirrelApplicationFolder);

        /// <summary>
        /// The AppID key is named after a program. Only the file name of the program ties it to the application, so the item stays questionable.
        /// </summary>
        public static readonly ConfidenceRecord ComAppIdByFileNameOnly = new(-3, Localisation.ConfidencePart_ComAppIdByFileNameOnly);

        public static readonly ConfidenceRecord ItemNameEqualsCompanyName = new(-2, Localisation.ConfidencePart_ItemNameEqualsCompanyName);

        public static readonly ConfidenceRecord ProductNameDodgyMatch = new(-2, Localisation.ConfidencePart_ProductNameDodgyMatch);

        public static readonly ConfidenceRecord InstallFolderNameMatch = new(1, Localisation.ConfidencePart_InstallFolderNameMatch);

        public static readonly ConfidenceRecord ProductNamePerfectMatch = new(2, Localisation.ConfidencePart_ProductNamePerfectMatch);

        public static readonly ConfidenceRecord QuestionableDirectoryName = new(-3, Localisation.ConfidencePart_QuestionableDirectoryName);

        public static readonly ConfidenceRecord IsUninstallerRegistryKey = new(20, Localisation.ConfidencePart_IsUninstallerRegistryKey);

        public static readonly ConfidenceRecord IsStoreApp = new(-10, Localisation.ConfidencePart_IsStoreApp);

        public static readonly ConfidenceRecord IsEmptyFolder = new(4, Localisation.Confidence_PF_EmptyFolder);

        public static readonly ConfidenceRecord ExecutablesArePresent = new(-4, Localisation.Confidence_PF_ExecsPresent);

        public static readonly ConfidenceRecord FilesArePresent = new(0, Localisation.Confidence_PF_FilesPresent);

        public static readonly ConfidenceRecord ManyFilesArePresent = new(-2, Localisation.Confidence_PF_ManyFilesPresent);

        public static readonly ConfidenceRecord ProgramNameIsStillUsed = new(-4, Localisation.Confidence_PF_NameIsUsed);

        public static readonly ConfidenceRecord FolderHasNoSubdirectories = new(2, Localisation.Confidence_PF_NoSubdirs);

        public static readonly ConfidenceRecord PublisherIsStillUsed = new(-4, Localisation.Confidence_PF_PublisherIsUsed);

        public static readonly ConfidenceRecord UsedBySimilarNamedApp = new(-2, Localisation.Confidence_UsedBySimilarNamedApp);

        public static readonly ConfidenceRecord DirectlyInsideKnownFolder = new(-1, Localisation.Confidence_DirectlyInsideKnownFolder);
    }
}