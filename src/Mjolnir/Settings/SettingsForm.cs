using Mjolnir.Settings;

namespace Mjolnir;

internal sealed class SettingsForm : Form
{
    private readonly CheckBox _ctrlCheckBox;
    private readonly CheckBox _altCheckBox;
    private readonly CheckBox _shiftCheckBox;
    private readonly TextBox _keyTextBox;
    private readonly Label _previewLabel;
    private readonly Button _captureButton;
    private readonly Button _clearKeyButton;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;

    private ActivationSettings _workingSettings;
    private bool _capturingKey;

    public SettingsForm()
    {
        _workingSettings = ActivationSettingsProvider.Current;

        Text = "Mjolnir Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 320);
        KeyPreview = true;
        ShowInTaskbar = false;

        var titleLabel = new Label
        {
            Text = "Activation shortcut",
            Font = new Font(Font.FontFamily, 10F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 16)
        };

        var instructionLabel = new Label
        {
            Text = "Choose the keys to hold while left-clicking a taskbar app button.\nAt least one modifier (Ctrl, Alt, or Shift) is required.",
            AutoSize = false,
            Size = new Size(388, 36),
            Location = new Point(16, 42)
        };

        _ctrlCheckBox = CreateModifierCheckBox("Ctrl", new Point(16, 88), _workingSettings.UseCtrl);
        _altCheckBox = CreateModifierCheckBox("Alt", new Point(96, 88), _workingSettings.UseAlt);
        _shiftCheckBox = CreateModifierCheckBox("Shift", new Point(176, 88), _workingSettings.UseShift);

        var keyLabel = new Label
        {
            Text = "Additional key (optional):",
            AutoSize = true,
            Location = new Point(16, 124)
        };

        _keyTextBox = new TextBox
        {
            ReadOnly = true,
            Location = new Point(16, 148),
            Size = new Size(180, 23),
            TabStop = false
        };

        _captureButton = new Button
        {
            Text = "Set key...",
            Location = new Point(206, 146),
            Size = new Size(90, 27)
        };
        _captureButton.Click += (_, _) => BeginKeyCapture();

        _clearKeyButton = new Button
        {
            Text = "Clear",
            Location = new Point(304, 146),
            Size = new Size(90, 27)
        };
        _clearKeyButton.Click += (_, _) =>
        {
            _workingSettings.MainKey = 0;
            UpdatePreview();
        };

        _previewLabel = new Label
        {
            AutoSize = false,
            Size = new Size(388, 40),
            Location = new Point(16, 186)
        };

        _saveButton = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.None,
            Location = new Point(224, 244),
            Size = new Size(80, 28)
        };
        _saveButton.Click += (_, _) => SaveSettings();

        _cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(314, 244),
            Size = new Size(80, 28)
        };

        var creditLabel = new Label
        {
            Text = "Made by TJ Kennedy",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(16, 286)
        };

        Controls.AddRange([
            titleLabel,
            instructionLabel,
            _ctrlCheckBox,
            _altCheckBox,
            _shiftCheckBox,
            keyLabel,
            _keyTextBox,
            _captureButton,
            _clearKeyButton,
            _previewLabel,
            _saveButton,
            _cancelButton,
            creditLabel
        ]);

        AcceptButton = _saveButton;
        CancelButton = _cancelButton;

        KeyDown += OnFormKeyDown;
        UpdatePreview();
    }

    private CheckBox CreateModifierCheckBox(string text, Point location, bool isChecked)
    {
        var checkBox = new CheckBox
        {
            Text = text,
            AutoSize = true,
            Location = location,
            Checked = isChecked
        };
        checkBox.CheckedChanged += (_, _) =>
        {
            ApplyModifierState();
            UpdatePreview();
        };
        return checkBox;
    }

    private void ApplyModifierState()
    {
        _workingSettings.UseCtrl = _ctrlCheckBox.Checked;
        _workingSettings.UseAlt = _altCheckBox.Checked;
        _workingSettings.UseShift = _shiftCheckBox.Checked;
    }

    private void BeginKeyCapture()
    {
        _capturingKey = true;
        _keyTextBox.Text = "Press a key...";
        Focus();
    }

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_capturingKey)
        {
            return;
        }

        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LControlKey or Keys.RControlKey
            or Keys.LMenu or Keys.RMenu or Keys.LShiftKey or Keys.RShiftKey)
        {
            return;
        }

        _workingSettings.MainKey = e.KeyValue;
        _capturingKey = false;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        ApplyModifierState();
        _keyTextBox.Text = _workingSettings.MainKey == 0
            ? "(none)"
            : ActivationSettings.GetKeyDisplayName(_workingSettings.MainKey);
        _previewLabel.Text = "Current shortcut: " + _workingSettings.ToDisplayString();
    }

    private void SaveSettings()
    {
        ApplyModifierState();

        if (!_workingSettings.IsValid)
        {
            MessageBox.Show(
                this,
                "Select at least one modifier key (Ctrl, Alt, or Shift).",
                "Invalid shortcut",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        ActivationSettingsProvider.Update(_workingSettings);
        DialogResult = DialogResult.OK;
        Close();
    }
}
