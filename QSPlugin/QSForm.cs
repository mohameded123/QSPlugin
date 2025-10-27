using System;
using System.Windows.Forms;

namespace QSPlugin
{
    public partial class QSForm : Form
    {
        public event EventHandler StartExtractionRequested;
        public event EventHandler FinishExtractionRequested;

        public QSForm()
        {
            InitializeComponent();
        }

        private void QSForm_Load(object sender, EventArgs e)
        {
            Text = "QS Extraction Tool";
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            StartExtractionRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnFinish_Click(object sender, EventArgs e)
        {
            FinishExtractionRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
