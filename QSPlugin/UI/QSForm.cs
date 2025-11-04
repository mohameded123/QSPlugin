using QSPlugin.MODELS;
using System;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace QSPlugin
{
    public partial class QSForm : Form
    {
        public event EventHandler<extractionunit> StartExtractionRequested;
        public event EventHandler<extractionunit> FinishExtractionRequested;
        public event EventHandler<bool> On_toggle_watcher;

        public event EventHandler<extractionunit> On_extraction_unit_change;


        public bool is_Watching = false;

        public QSForm(bool is_Watching)
        {
            InitializeComponent();
            cb_ext_unit.DataSource = Enum.GetValues(typeof(extractionunit));
            this.is_Watching = is_Watching;
            cb_ext_unit.SelectedItem = extractionunit.mm;
        }

        private void QSForm_Load(object sender, EventArgs e)
        {
            Text = "QS Extraction Tool";
        }

        public void btnStart_Click(object sender, EventArgs e)
        {
            var selectedUnit = (extractionunit)Enum.Parse(typeof(extractionunit), cb_ext_unit.SelectedItem.ToString());


            StartExtractionRequested?.Invoke(this, selectedUnit);
        }

        private void btnFinish_Click(object sender, EventArgs e)
        {
            var selectedUnit = (extractionunit)Enum.Parse(typeof(extractionunit), cb_ext_unit.SelectedItem.ToString());

            FinishExtractionRequested?.Invoke(this, selectedUnit);
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void cb_ext_unit_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selectedUnit = (extractionunit)Enum.Parse(typeof(extractionunit), cb_ext_unit.SelectedItem.ToString());
            On_extraction_unit_change?.Invoke(this, selectedUnit);

        }

        private void btnToggleWatcher_Click(object sender, EventArgs e)
        {

           // btnToggleWatcher.Text = _watcher != null && _watcher.IsWatching ? "Stop Live Sync" : "Start Live Sync";
            if (is_Watching)
            {
                btnToggleWatcher.Text = "Start Live Sync";
                is_Watching = false;
            }
            else
            {
                btnToggleWatcher.Text = "Stop Live Sync";
                is_Watching = true;
            }
            On_toggle_watcher?.Invoke(sender, is_Watching);
        }
        
    }
}
