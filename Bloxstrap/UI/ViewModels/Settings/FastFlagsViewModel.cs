using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Enums.FlagPresets;
using System.Windows;
using Bloxstrap.UI.Elements.Settings.Pages;
using Wpf.Ui.Mvvm.Contracts;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Navigation;

using Bloxstrap.Models.Persistable;
using System.Collections.ObjectModel;
using System.Linq;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        private Dictionary<string, object>? _preResetFlags;

        public event EventHandler? RequestPageReloadEvent;
        
        public event EventHandler? OpenFlagEditorEvent;

        private void OpenFastFlagEditor() => OpenFlagEditorEvent?.Invoke(this, EventArgs.Empty);

        public ICommand OpenFastFlagEditorCommand => new RelayCommand(OpenFastFlagEditor);

        public ObservableCollection<ConfigProfile> Profiles => new(App.Profiles.Prop);

        private ConfigProfile? _selectedProfile;
        public ConfigProfile? SelectedProfile
        {
            get => _selectedProfile;
            set
            {
                _selectedProfile = value;
                OnPropertyChanged(nameof(SelectedProfile));
                OnPropertyChanged(nameof(CanApplyProfile));
            }
        }

        public bool CanApplyProfile => SelectedProfile != null;

        public ICommand ApplyProfileCommand => new RelayCommand(() =>
        {
            if (SelectedProfile == null) return;
            App.FastFlags.Prop.Clear();
            foreach (var kvp in SelectedProfile.FastFlags)
            {
                App.FastFlags.Prop[kvp.Key] = kvp.Value;
            }
            App.Settings.Prop.Theme = SelectedProfile.Theme;
            App.Settings.Prop.SelectedCustomTheme = SelectedProfile.SelectedCustomTheme;
            App.FastFlags.Save();
            App.Settings.Save();
            
            if (Application.Current.MainWindow is Bloxstrap.UI.Elements.Settings.MainWindow mainWindow)
            {
                mainWindow.ProfileAppliedSnackbar.Message = $"Профиль '{SelectedProfile.Name}' успешно применен!";
                mainWindow.ProfileAppliedSnackbar.Show();
            }

            RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
        });

        public ICommand SaveProfileCommand => new RelayCommand<string>((profileName) =>
        {
            if (string.IsNullOrWhiteSpace(profileName)) return;
            var existing = App.Profiles.Prop.FirstOrDefault(p => p.Name == profileName);
            if (existing != null)
            {
                existing.FastFlags = new(App.FastFlags.Prop);
                existing.Theme = App.Settings.Prop.Theme;
                existing.SelectedCustomTheme = App.Settings.Prop.SelectedCustomTheme;
            }
            else
            {
                App.Profiles.Prop.Add(new ConfigProfile
                {
                    Name = profileName,
                    FastFlags = new(App.FastFlags.Prop),
                    Theme = App.Settings.Prop.Theme,
                    SelectedCustomTheme = App.Settings.Prop.SelectedCustomTheme
                });
            }
            App.Profiles.Save();
            OnPropertyChanged(nameof(Profiles));
        });

        public ICommand DeleteProfileCommand => new RelayCommand(() =>
        {
            if (SelectedProfile == null) return;
            App.Profiles.Prop.Remove(SelectedProfile);
            App.Profiles.Save();
            SelectedProfile = null;
            OnPropertyChanged(nameof(Profiles));
        });

        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }

        public IReadOnlyDictionary<MSAAMode, string?> MSAALevels => FastFlagManager.MSAAModes;

        public MSAAMode SelectedMSAALevel
        {
            get => MSAALevels.FirstOrDefault(x => x.Value == App.FastFlags.GetPreset("Rendering.MSAA")).Key;
            set => App.FastFlags.SetPreset("Rendering.MSAA", MSAALevels[value]);
        }

        public IReadOnlyDictionary<RenderingMode, string> RenderingModes => FastFlagManager.RenderingModes;

        public RenderingMode SelectedRenderingMode
        {
            get => App.FastFlags.GetPresetEnum(RenderingModes, "Rendering.Mode", "True");
            set
            {
                if (value != RenderingMode.Vulkan)
                    App.Settings.Prop.FakeBorderlessFullscreen = false; // vulkan exclusive

                App.FastFlags.SetPresetEnum("Rendering.Mode", value.ToString(), "True");
            }
        }

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
        }

        private static readonly string[] LODLevels = { "L0", "L12", "L23", "L34" };

        public bool FRMQualityOverrideEnabled
        {
            get => App.FastFlags.GetPreset("Rendering.FRMQualityOverride") != null;
            set
            {
                if (value)
                    FRMQualityOverride = 21;
                else
                    App.FastFlags.SetPreset("Rendering.FRMQualityOverride", null);

                OnPropertyChanged(nameof(FRMQualityOverride));
                OnPropertyChanged(nameof(FRMQualityOverrideEnabled));
            }
        }

        public int FRMQualityOverride
        {
            get => int.TryParse(App.FastFlags.GetPreset("Rendering.FRMQualityOverride"), out var x) ? x : 21;
            set
            {
                App.FastFlags.SetPreset("Rendering.FRMQualityOverride", value);

                OnPropertyChanged(nameof(FRMQualityOverride));
            }
        }

        public bool MeshQualityEnabled
        {
            get => App.FastFlags.GetPreset("Geometry.MeshLOD.Static") != null;
            set
            {
                if (value)
                {
                    // we enable level 3 by default
                    MeshQuality = 3;
                }
                else
                {
                    foreach (string level in LODLevels)
                        App.FastFlags.SetPreset($"Geometry.MeshLOD.{level}", null);

                    App.FastFlags.SetPreset("Geometry.MeshLOD.Static", null);
                }

                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }

        public int MeshQuality
        {
            get => int.TryParse(App.FastFlags.GetPreset("Geometry.MeshLOD.Static"), out var x) ? x : 0;
            set
            {
                // holy..
                int clamped = Math.Clamp(value, 0, LODLevels.Length - 1);

                for (int i = 0; i < LODLevels.Length; i++)
                {
                    int lodValue = (Math.Clamp(clamped - i, 0, 3) + 1) * 250;
                    string lodLevel = LODLevels[i];

                    App.FastFlags.SetPreset($"Geometry.MeshLOD.{lodLevel}", lodValue);
                }

                App.FastFlags.SetPreset("Geometry.MeshLOD.Static", clamped);
                OnPropertyChanged(nameof(MeshQuality));
                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }

        public bool ResetConfiguration
        {
            get => _preResetFlags is not null;

            set
            {
                if (value)
                {
                    _preResetFlags = new(App.FastFlags.Prop);
                    App.FastFlags.Prop.Clear();
                }
                else
                {
                    App.FastFlags.Prop = _preResetFlags!;
                    _preResetFlags = null;
                }

                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
