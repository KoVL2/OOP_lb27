using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace WpfFileExplorer
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<FileItem> Files { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            Files = new ObservableCollection<FileItem>();
            lvFiles.ItemsSource = Files;
            LoadDrives();
        }

        public class FileItem
        {
            public string Name { get; set; }
            public string Path { get; set; }
            public string Type { get; set; }
            public string Size { get; set; }
            public string Modified { get; set; }
            public bool IsDirectory { get; set; }
        }

        //завантаженя дисків
        private void LoadDrives()
        {
            tvDrives.Items.Clear();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                TreeViewItem item = new TreeViewItem();
                item.Header = drive.Name;
                item.Tag = drive.Name;
                tvDrives.Items.Add(item);

                //завантажуємо вміст диска
                LoadDirectories(item);
            }
        }

        //завантаження вмісту папки/диска
        private void LoadDirectories(TreeViewItem parent)
        {
            string path = parent.Tag.ToString();
            parent.Items.Clear();

            try
            {
                //додаємо підпапки
                foreach (string dir in Directory.GetDirectories(path))
                {
                    DirectoryInfo info = new DirectoryInfo(dir);
                    TreeViewItem item = new TreeViewItem();
                    item.Header = info.Name;
                    item.Tag = dir;
                    parent.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка доступу: " + ex.Message);
            }
        }

        //вибір елемента в дереві
        private void tvDrives_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (tvDrives.SelectedItem is TreeViewItem selected)
            {
                string path = selected.Tag?.ToString();
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    txtPath.Text = path;
                    LoadFiles(path);
                    ShowDirectoryProperties(path);
                }
            }
        }

        //завантаження файлів у listview
        private void LoadFiles(string path)
        {
            Files.Clear();
            try
            {
                string filter = (cmbFilter.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "*.*";

                // Додаємо папки
                foreach (string dir in Directory.GetDirectories(path))
                {
                    DirectoryInfo info = new DirectoryInfo(dir);
                    Files.Add(new FileItem
                    {
                        Name = info.Name,
                        Path = dir,
                        Type = "Папка",
                        Size = "",
                        Modified = info.LastWriteTime.ToString(),
                        IsDirectory = true
                    });
                }

                // Додаємо файли з фільтром
                foreach (string file in Directory.GetFiles(path, filter))
                {
                    FileInfo info = new FileInfo(file);
                    Files.Add(new FileItem
                    {
                        Name = info.Name,
                        Path = file,
                        Type = info.Extension,
                        Size = FormatSize(info.Length),
                        Modified = info.LastWriteTime.ToString(),
                        IsDirectory = false
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка: " + ex.Message);
            }
        }

        //властивості папки
        private void ShowDirectoryProperties(string path)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(path);
                tbProperties.Text =
                    $"Назва: {dir.Name}\n" +
                    $"Повний шлях: {dir.FullName}\n" +
                    $"Розмір: {FormatSize(GetDirectorySize(path))}\n" +
                    $"Створено: {dir.CreationTime}\n" +
                    $"Змінено: {dir.LastWriteTime}\n" +
                    $"Доступ: {dir.LastAccessTime}\n" +
                    $"Атрибути: {dir.Attributes}";
            }
            catch { }
        }

        //властивості файлу
        private void ShowFileProperties(string path)
        {
            try
            {
                FileInfo file = new FileInfo(path);
                tbProperties.Text =
                    $"Назва: {file.Name}\n" +
                    $"Повний шлях: {file.FullName}\n" +
                    $"Тип: {file.Extension}\n" +
                    $"Розмір: {FormatSize(file.Length)}\n" +
                    $"Створено: {file.CreationTime}\n" +
                    $"Змінено: {file.LastWriteTime}\n" +
                    $"Доступ: {file.LastAccessTime}\n" +
                    $"Атрибути: {file.Attributes}";
            }
            catch { }
        }

        //перегляд вмісту файлу
        private void ShowFileContent(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".gif")
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    imgPreview.Source = bitmap;
                }
                catch { imgPreview.Source = null; }
            }
            else if (ext == ".txt")
            {
                txtFileContent.Text = File.ReadAllText(path);
            }
            else
            {
                txtFileContent.Text = "(Файл не є текстовим або графічним)";
                imgPreview.Source = null;
            }
        }

        //вибір елемента в listview
        private void lvFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                txtPath.Text = selected.Path;
                if (selected.IsDirectory)
                {
                    LoadFiles(selected.Path);
                    ShowDirectoryProperties(selected.Path);
                }
                else
                {
                    ShowFileProperties(selected.Path);
                    ShowFileContent(selected.Path);
                }
            }
        }

        //подвійний клік для відкриття папки
        private void lvFiles_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected && selected.IsDirectory)
            {
                LoadFiles(selected.Path);
                ShowDirectoryProperties(selected.Path);
            }
        }

        //кнопка вгору
        private void btnUp_Click(object sender, RoutedEventArgs e)
        {
            string path = txtPath.Text;
            if (Directory.Exists(path))
            {
                DirectoryInfo dir = new DirectoryInfo(path);
                if (dir.Parent != null)
                {
                    txtPath.Text = dir.Parent.FullName;
                    LoadFiles(txtPath.Text);
                    ShowDirectoryProperties(txtPath.Text);
                }
            }
        }

        //кнопка оновити
        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            if (Directory.Exists(txtPath.Text))
            {
                LoadFiles(txtPath.Text);
                ShowDirectoryProperties(txtPath.Text);
            }
        }

        //фільтрація
        private void cmbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(txtPath.Text) && Directory.Exists(txtPath.Text))
                LoadFiles(txtPath.Text);
        }

        //ввід шляху вручну
        private void txtPath_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter && Directory.Exists(txtPath.Text))
            {
                LoadFiles(txtPath.Text);
                ShowDirectoryProperties(txtPath.Text);
            }
        }

        //допоміжні функції
        private long GetDirectorySize(string path)
        {
            long size = 0;
            try
            {
                foreach (string file in Directory.GetFiles(path))
                    size += new FileInfo(file).Length;
                foreach (string dir in Directory.GetDirectories(path))
                    size += GetDirectorySize(dir);
            }
            catch { }
            return size;
        }

        private string FormatSize(long bytes)
        {
            if (bytes >= 1073741824)
                return $"{bytes / 1073741824.0:F2} ГБ";
            if (bytes >= 1048576)
                return $"{bytes / 1048576.0:F2} МБ";
            if (bytes >= 1024)
                return $"{bytes / 1024.0:F2} КБ";
            return $"{bytes} Б";
        }
    }
}