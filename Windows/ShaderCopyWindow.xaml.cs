using Frosty.Controls;
using Frosty.Core;
using FrostySdk;
using FrostySdk.Managers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ShaderDataPlugin.Windows
{
    /// <summary>
    /// Interaction logic for ShaderCopyWindow.xaml
    /// </summary>
    public partial class ShaderCopyWindow : FrostyDockableWindow
    {
        public ResAssetEntry SelectedSourceDb { get; private set; }
        public ResAssetEntry SelectedTargetDb { get; private set; }

        private EbxAssetEntry selectedEntry;

        private List<string> dbs = new List<string>();
        private List<string> entryDbs = new List<string>();

        public ShaderCopyWindow(EbxAssetEntry entry)
        {
            InitializeComponent();

            selectedEntry = entry;

            shaderDisplayName.Text = selectedEntry.Filename;
            shaderName.Text = selectedEntry.Name;

            PopulateDbs();
            AddToDbList();

            PopulateComboBox(sourceComboBox);
            PopulateComboBox(targetComboBox);
            SelectedSourceDb = GetDbEntry(dbs[0]);
            SelectedTargetDb = GetDbEntry(dbs[0]);

            Validate();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void SourceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string db = (sourceComboBox.SelectedItem as ComboBoxItem).Content as string;
            SelectedSourceDb = GetDbEntry(db);
            Validate();
        }

        private void TargetComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string db = (targetComboBox.SelectedItem as ComboBoxItem).Content as string;
            SelectedTargetDb = GetDbEntry(db);
            Validate();
        }

        private void Validate()
        {
            bool valid = true;

            if (SelectedSourceDb == null || SelectedTargetDb == null)
            {
                valid = false;
            }
            else if (SelectedSourceDb.Name == SelectedTargetDb.Name)
            {
                valid = false;
            }
            else if (!entryDbs.Contains(GetDbName(SelectedSourceDb.Name)))
            {
                valid = false;
            }
            else if (entryDbs.Contains(GetDbName(SelectedTargetDb.Name)))
            {
                valid = false;
            }

            copyButton.IsEnabled = valid;
        }

        private void PopulateDbs()
        {
            foreach (ResAssetEntry entry in App.AssetManager.EnumerateRes((uint)Utils.HashString("IShaderDatabase", true)))
            {
                dbs.Add(entry.Path);
            }

            dbs.Sort();
        }

        private void PopulateComboBox(ComboBox comboBox)
        {
            foreach (string db in dbs)
            {
                ComboBoxItem item = new ComboBoxItem
                {
                    Content = db
                };

                comboBox.Items.Add(item);
            }

            comboBox.SelectedIndex = 0;
        }

        private void AddToDbList()
        {
            entryDbs = dbs.Where(s => selectedEntry.Bundles.Any(b => s == GetDbName(App.AssetManager.GetBundleEntry(b).Name))).ToList();

            List<string> addedDbs =
                dbs.Where(s => selectedEntry.AddedBundles.Any(b => s == GetDbName(App.AssetManager.GetBundleEntry(b).Name))).ToList();

            entryDbs.AddRange(addedDbs);

            foreach (string db in entryDbs)
            {
                TextBlock tb = new TextBlock
                {
                    Text = db,
                    Margin = new Thickness(0, 2, 0, 2),
                    FontSize = 12,
                    Foreground = Resources["FontColor"] as Brush
                };

                dbList.Children.Add(tb);
            }
        }

        private string GetDbName(string name)
        {
            return name.Replace("/shaderdb", "").Replace("win32/", "");
        }

        private ResAssetEntry GetDbEntry(string path)
        {
            return App.AssetManager.GetResEntry(path + "/shaderdb");
        }
    }
}
