#nullable enable

namespace CopaMundo2026.Forms;

partial class FormPrincipal
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        // AutoScaleMode é definido em ConfigurarFormulario() como None
        // para evitar problemas de DPI em telas com escala alta.
    }
}