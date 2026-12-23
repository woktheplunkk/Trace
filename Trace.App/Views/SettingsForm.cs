namespace Trace.App.Views;

/// <summary>Небольшое отдельное окно настроек. Пока здесь только громкость.</summary>
public sealed class SettingsForm : Form
{
    private readonly TrackBar volumeSlider;
    private readonly Label volumeValue;

    public int Volume => volumeSlider.Value;

    public SettingsForm(int currentVolume)
    {
        Text = "Настройки";
        ClientSize = new Size(390, 190);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(18, 24, 36);
        ForeColor = Color.White;

        var heading = new Label
        {
            Text = "НАСТРОЙКИ ЗВУКА", AutoSize = true,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Location = new Point(24, 20), ForeColor = Color.White
        };
        var caption = new Label
        {
            Text = "Громкость", AutoSize = true,
            Location = new Point(26, 67), ForeColor = Color.Gainsboro
        };
        volumeValue = new Label
        {
            Text = $"{Math.Clamp(currentVolume, 0, 100)}%", AutoSize = true,
            Location = new Point(326, 67), ForeColor = Color.LightSkyBlue
        };
        volumeSlider = new TrackBar
        {
            Minimum = 0, Maximum = 100, TickFrequency = 10,
            Value = Math.Clamp(currentVolume, 0, 100), SmallChange = 1,
            LargeChange = 10, Location = new Point(20, 88), Size = new Size(350, 45),
            BackColor = BackColor
        };
        volumeSlider.ValueChanged += (_, _) => volumeValue.Text = $"{volumeSlider.Value}%";
        var hint = new Label
        {
            Text = "0% — без звука     100% — максимальная громкость",
            AutoSize = true, Location = new Point(25, 137),
            ForeColor = Color.Silver, Font = new Font("Segoe UI", 8)
        };
        var apply = new Button
        {
            Text = "Сохранить", DialogResult = DialogResult.OK,
            Location = new Point(275, 158), Size = new Size(95, 26)
        };
        AcceptButton = apply;

        Controls.AddRange(new Control[] { heading, caption, volumeValue, volumeSlider, hint, apply });
    }
}
