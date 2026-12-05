using System.ComponentModel;
using Twain.Core.Plugin;
using Twain.Core.TwainSettings;

namespace Twain.Core.CustomModules;

/// <summary>
/// Stores the configured custom-module state independently of the user
/// interface used to edit it.
/// </summary>
public sealed class CustomModuleState : INotifyPropertyChanged
{
    /// <summary>
    /// Raised when the configured or compiled module state changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Notifies consumers that the custom module state has changed.
    /// </summary>
    private void NotifyStateChanged()
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(string.Empty));
    }

    /// <summary>
    /// Gets or sets the custom module source code.
    /// </summary>
    private string _code = string.Empty;

    /// <summary>
    /// Gets or sets the custom module source code.
    /// </summary>
    public string Code
    {
        get => _code;

        set
        {
            if (_code == value)
                return;

            _code = value;
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// Gets or sets the programming language used by the custom module.
    /// </summary>
    private string _language = string.Empty;

    /// <summary>
    /// Gets or sets the programming language used by the custom module.
    /// </summary>
    public string Language
    {
        get => _language;

        set
        {
            if (_language == value)
                return;

            _language = value;
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the custom module is enabled.
    /// </summary>
    private bool _moduleEnabled;

    /// <summary>
    /// Gets or sets a value indicating whether the custom module is enabled.
    /// </summary>
    public bool ModuleEnabled
    {
        get => _moduleEnabled;

        set
        {
            if (_moduleEnabled == value)
                return;

            _moduleEnabled = value;
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// Gets the currently compiled custom module.
    /// </summary>
    public IModule? Module { get; private set; }

    /// <summary>
    /// Gets the most recent compilation and loading status.
    /// </summary>
    public CustomModuleCompilationStatus CompilationStatus
    {
        get;
        private set;
    } = CustomModuleCompilationStatus.NotCompiled;

    /// <summary>
    /// Gets the time the current module was successfully compiled and loaded.
    /// </summary>
    public DateTimeOffset? LastCompiledAt
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets a value indicating whether the custom module is enabled and has
    /// a compiled module available for processing.
    /// </summary>
    public bool ModuleUsable =>
        ModuleEnabled && Module is not null;

    /// <summary>
    /// Stores the successfully compiled custom module and its compilation status.
    /// </summary>
    public void SetModule(
        IModule module,
        bool hasWarnings = false)
    {
        ArgumentNullException.ThrowIfNull(module);

        Module = module;

        CompilationStatus = hasWarnings
            ? CustomModuleCompilationStatus.Warning
            : CustomModuleCompilationStatus.Success;

        LastCompiledAt = DateTimeOffset.Now;

        NotifyStateChanged();
    }

    /// <summary>
    /// Clears the currently compiled module and resets its status.
    /// </summary>
    public void SetModuleNotBuilt()
    {
        Module = null;
        CompilationStatus = CustomModuleCompilationStatus.NotCompiled;
        LastCompiledAt = null;

        NotifyStateChanged();
    }

    /// <summary>
    /// Records a compilation or module-loading failure.
    /// </summary>
    public void SetCompilationFailed()
    {
        Module = null;
        CompilationStatus = CustomModuleCompilationStatus.Failed;
        LastCompiledAt = null;

        NotifyStateChanged();
    }

    /// <summary>
    /// Restores custom module settings from Twain preferences.
    /// </summary>
    public void LoadFromPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        Code = preferences.Module.Code;
        Language = preferences.Module.Language;
        ModuleEnabled = preferences.Module.Enabled;

        // Previously compiled code must not remain active
        // after loading a different settings file.
        SetModuleNotBuilt();
    }

    /// <summary>
    /// Copies the current custom module settings into Twain preferences.
    /// </summary>
    public void SaveToPreferences(UserPrefs preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        preferences.Module.Code = Code;
        preferences.Module.Language = Language;
        preferences.Module.Enabled = ModuleEnabled;
    }
}