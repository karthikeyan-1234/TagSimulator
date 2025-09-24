using System.Reflection;

using TagSimulator.Functionality;
using TagSimulator.Models;
using TagSimulator.Services;
using TagSimulator.Simulations;

namespace TagSimulator
{
    public partial class Form1 : Form
    {
        // Holds the discovered simulation functions (Name -> MethodInfo)
        private readonly Dictionary<string, MethodInfo> _simulationFunctions = new Dictionary<string, MethodInfo>();
        private readonly Dictionary<int, CancellationTokenSource> _runningTasks = new Dictionary<int, CancellationTokenSource>();
        private readonly Random _random = new Random();
        private readonly SimulationFunctions _simulations = new SimulationFunctions();


        public Form1()
        {
            InitializeComponent();
            DiscoverSimulationFunctions(); // Find all available simulation functions
            SetupDataGridView();
        }

        /// <summary>
        /// Uses reflection to find all methods marked with [SimulationFunction]
        /// and adds them to our dictionary.
        /// </summary>
        private void DiscoverSimulationFunctions()
        {
            // Change this.GetType() to typeof(Simulations)
            var methods = typeof(SimulationFunctions)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.GetCustomAttributes(typeof(SimulationFunctionAttribute), false).Length > 0);

            foreach (var method in methods)
            {
                _simulationFunctions[method.Name] = method;
            }
        }


        private void SetupDataGridView()
        {
            // --- DataGridView Basic Setup ---
            dataGridView1.AllowUserToAddRows = false; // We'll use a button instead
            dataGridView1.AllowUserToDeleteRows = true;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.BackgroundColor = Color.FromArgb(45, 45, 48);
            dataGridView1.BorderStyle = BorderStyle.None;
            dataGridView1.DefaultCellStyle.BackColor = Color.FromArgb(60, 60, 63);
            dataGridView1.DefaultCellStyle.ForeColor = Color.White;
            dataGridView1.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 122, 204);
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.White;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(28, 28, 28);
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            dataGridView1.EnableHeadersVisualStyles = false;

            // --- Define Columns ---
            var tagNameCol = new DataGridViewTextBoxColumn
            {
                Name = "TagName",
                HeaderText = "Tag Name",
                FillWeight = 25
            };

            var dataTypeCol = new DataGridViewComboBoxColumn
            {
                Name = "DataType",
                HeaderText = "Data Type",
                FillWeight = 20,
                DataSource = new[] { "Int", "Double", "Bool" },
                FlatStyle = FlatStyle.Flat
            };

            var lowValCol = new DataGridViewTextBoxColumn { Name = "LowValue", HeaderText = "Low Value", FillWeight = 15 };
            var highValCol = new DataGridViewTextBoxColumn { Name = "HighValue", HeaderText = "High Value", FillWeight = 15 };

            var intervalCol = new DataGridViewTextBoxColumn
            {
                Name = "Interval",
                HeaderText = "Interval (ms)",
                FillWeight = 15
            };

            var functionCol = new DataGridViewComboBoxColumn
            {
                Name = "Function",
                HeaderText = "Function",
                FillWeight = 20,
                // Dynamically populate the dropdown from discovered functions
                DataSource = _simulationFunctions.Keys.ToList(),
                FlatStyle = FlatStyle.Flat
            };

            var currentValueCol = new DataGridViewTextBoxColumn
            {
                Name = "CurrentValue",
                HeaderText = "Current Value",
                FillWeight = 20,
                ReadOnly = true // This column is for display only
            };




            dataGridView1.Columns.AddRange(tagNameCol, dataTypeCol, lowValCol, highValCol, intervalCol, functionCol, currentValueCol);
        }

        private void addTagButton_Click(object sender, EventArgs e)
        {
            // Add a new row with default values
            int rowIndex = dataGridView1.Rows.Add();
            dataGridView1.Rows[rowIndex].Cells["TagName"].Value = $"Tag{rowIndex + 1}";
            dataGridView1.Rows[rowIndex].Cells["DataType"].Value = "Int";
            dataGridView1.Rows[rowIndex].Cells["LowValue"].Value = "0";
            dataGridView1.Rows[rowIndex].Cells["HighValue"].Value = "100";
            dataGridView1.Rows[rowIndex].Cells["Interval"].Value = "1000";
            // Set default function to the first one found
            if (_simulationFunctions.Keys.Any())
            {
                dataGridView1.Rows[rowIndex].Cells["Function"].Value = _simulationFunctions.Keys.First();
            }
        }

        private async void startButton_Click(object sender, EventArgs e)
        {
            if (_runningTasks.Any())
            {
                MessageBox.Show("Simulation is already running. Please stop it first.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;

                // --- 1. Parse and Validate Input ---
                if (!int.TryParse(row.Cells["Interval"].Value?.ToString(), out int interval) || interval <= 0)
                {
                    MessageBox.Show($"Invalid interval for tag '{row.Cells["TagName"].Value}'. Please enter a positive number.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue; // Skip this tag
                }

                var config = new TagConfiguration
                {
                    RowIndex = row.Index,
                    TagName = row.Cells["TagName"].Value?.ToString()!,
                    DataType = row.Cells["DataType"].Value?.ToString()!,
                    LowValue = row.Cells["LowValue"].Value?.ToString()!,
                    HighValue = row.Cells["HighValue"].Value?.ToString()!,
                    Interval = interval,
                    Function = row.Cells["Function"].Value?.ToString()!,
                    State = 0.0 // Initialize state for stateful functions
                };

                // --- 2. Start Simulation Task for the Tag ---
                var cts = new CancellationTokenSource();
                _runningTasks[row.Index] = cts;

                // Launch the task, but don't wait for it to complete (fire and forget)
                _ = SimulateTagAsync(config, cts.Token);
            }

            startButton.Enabled = false;
            stopButton.Enabled = true;
            addTagButton.Enabled = false;
        }

        private void stopButton_Click(object sender, EventArgs e)
        {
            // Signal all running tasks to cancel
            foreach (var cts in _runningTasks.Values)
            {
                cts.Cancel();
            }
            _runningTasks.Clear();

            startButton.Enabled = true;
            stopButton.Enabled = false;
            addTagButton.Enabled = true;
        }

        private async Task SimulateTagAsync(TagConfiguration config, CancellationToken token)
        {
            // Check if the selected function exists in our dictionary
            if (string.IsNullOrEmpty(config.Function) || !_simulationFunctions.TryGetValue(config.Function, out var functionToExecute))
            {
                UpdateGridCellValue(config.RowIndex, "CurrentValue", "ERROR: Function not found");
                return;
            }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    // Dynamically invoke the selected function
                    object value = functionToExecute.Invoke(_simulations, new object[] { config })!;

                    UpdateGridCellValue(config.RowIndex, "CurrentValue", value?.ToString()!);

                    await Task.Delay(config.Interval, token);
                }
                catch (TaskCanceledException) { break; }
                catch (Exception ex)
                {
                    // If the invoked function throws an error, display it
                    UpdateGridCellValue(config.RowIndex, "CurrentValue", $"ERROR: {ex.InnerException?.Message ?? ex.Message}");
                    break;
                }
            }
            UpdateGridCellValue(config.RowIndex, "CurrentValue", "");
        }

        private void UpdateGridCellValue(int rowIndex, string columnName, string value)
        {
            if (dataGridView1.InvokeRequired)
            {
                // If called from a background thread, marshal the call to the UI thread
                dataGridView1.Invoke(new Action(() => UpdateGridCellValue(rowIndex, columnName, value)));
            }
            else
            {
                // If already on the UI thread, update directly
                if (rowIndex < dataGridView1.Rows.Count)
                {
                    dataGridView1.Rows[rowIndex].Cells[columnName].Value = value;
                }
            }
        }
    }
}
