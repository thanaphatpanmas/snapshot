using System.Drawing;
using System.Windows.Forms;

class TextPromptForm : ThemedForm
{
    readonly TextBox textBox = new TextBox();

    public string EnteredText { get { return textBox.Text; } }

    public TextPromptForm()
    {
        Text = Loc.T("markup.textPrompt");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        int padding = DisplayScale.Scale(20);
        ClientSize = new Size(DisplayScale.Scale(380), DisplayScale.Scale(124));

        var frame = new InputFrame(textBox) { Location = new Point(padding, padding), Width = ClientSize.Width - 2 * padding };
        var cancelButton = new ThemedButton { Text = Loc.T("common.cancel"), DialogResult = DialogResult.Cancel };
        var okButton = new ThemedButton { Text = Loc.T("common.ok"), DialogResult = DialogResult.OK, Look = ButtonLook.Accent };
        Size buttonSize = new Size(DisplayScale.Scale(96), DisplayScale.Scale(32));
        cancelButton.Size = buttonSize;
        okButton.Size = buttonSize;
        int buttonTop = ClientSize.Height - padding - buttonSize.Height;
        cancelButton.Location = new Point(ClientSize.Width - padding - buttonSize.Width, buttonTop);
        okButton.Location = new Point(cancelButton.Left - DisplayScale.Scale(8) - buttonSize.Width, buttonTop);

        Controls.Add(frame);
        Controls.Add(okButton);
        Controls.Add(cancelButton);
        AcceptButton = okButton;
        CancelButton = cancelButton;
        ActiveControl = textBox;
    }
}
