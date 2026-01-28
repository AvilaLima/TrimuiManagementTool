using Microsoft.Data.Sqlite;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Path = System.IO.Path;
using TrimuiManagementTool.Classes;

namespace TrimuiManagementTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Esta lista armazena os jogos que aparecem no DataGrid
        public ObservableCollection<GameItem> Games { get; set; } = new();
        private string currentBasePath = "";
        private string currentSystemName = "";
        public MainWindow()
        {
            SQLitePCL.Batteries.Init();
            InitializeComponent();
        }
        // --- Método para tratar nome dos caminhos da imagem e da label
        private string SetNamesProperly(string path)
        {    
            // Procurar por "../../"
            int indice = path.IndexOf("../../", StringComparison.Ordinal);

            if (indice < 0)
            {
                // Se não encontrar, tentar encontrar "../" como fallback
                indice = path.LastIndexOf("../", StringComparison.Ordinal);
                if (indice >= 0)
                {
                    return path.Substring(indice + 3);
                }

                return path; // Retorna original se não encontrar padrão
            }

            // Retornar tudo após "../../"
            return path.Substring(indice + 6);
        }

        // --- MÉTODO 1: Carrega as pastas de sistemas no TreeView ---
        private void LoadSystems(string rootPath)
        {
            currentBasePath = rootPath;
            MyTreeView.Items.Clear();
            string emuPath = Path.Combine(rootPath, "Emus");

            if (Directory.Exists(emuPath))
            {
                var directories = Directory.GetDirectories(emuPath);
                foreach (var dir in directories)
                {
                    string systemName = Path.GetFileName(dir);
                    TreeViewItem item = new TreeViewItem { Header = systemName };

                    // Evento: Quando clicar no nome do sistema no TreeView// Evento: Quando clicar no nome do sistema no TreeView
                    item.Selected += (s, e) =>
                    {
                        currentSystemName = systemName;
                        LoadSystemDatabase(rootPath, systemName);
                    };

                    MyTreeView.Items.Add(item);
                }
            }
        }

        // --- MÉTODO 2: Abre o ficheiro .db do sistema selecionado ---
        private void LoadSystemDatabase(string rootPath, string systemName)
        {
            // No TrimUI Smart Pro, o cache fica nesta estrutura:
            string dbPath = Path.Combine(rootPath, "Roms", systemName, $"{systemName}_cache7.db");

            if (File.Exists(dbPath))
            {
                // Aqui chamamos aquela lógica de SQLite que fizemos antes
                ReadGamesFromSqlite(dbPath);
                TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] {systemName} carregado.";
            }
            else
            {
                TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Erro: Cache não encontrado para {systemName}.";
                Games.Clear();
            }
        }
        // --- MÉTODO AUXILIAR: Lê o SQLite (Aquele que criamos antes) ---
        private void ReadGamesFromSqlite(string dbFilePath)
        {
            Games.Clear();
            using (var connection = new SqliteConnection($"Data Source={dbFilePath}"))
            {
                connection.Open();

                // Busca o nome da tabela automaticamente
                var tableCmd = connection.CreateCommand();
                tableCmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name LIKE '%_roms' LIMIT 1";
                var tableName = tableCmd.ExecuteScalar()?.ToString();

                if (string.IsNullOrEmpty(tableName)) return;

                var command = connection.CreateCommand();
                command.CommandText = $"SELECT disp, path, imgpath FROM {tableName}";

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        // Dentro do loop do reader.Read()
                        string rawImgPath = reader.IsDBNull(2) ? "" : SetNamesProperly(String.Format("{0}", reader[2]));

                        // Se o caminho começa com ../.. significa que ele é relativo à pasta do emulador
                        // Vamos converter para o caminho real do Windows no seu Cartão SD
                        string finalImgPath = rawImgPath;

                        Games.Add(new GameItem
                        {
                            Label = reader.IsDBNull(0) ? "" : SetNamesProperly(String.Format("{0}", reader[0])),
                            RomPath = reader.IsDBNull(1) ? "" : SetNamesProperly(String.Format("{0}", reader[1])),
                            ImgPath = finalImgPath // Agora com o caminho pronto para o Windows
                        });
                    }
                }
                DtgGames.ItemsSource = Games;
            }
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog();
            dialog.Title = "Selecione a raiz do cartão SD do TrimUI";

            if (dialog.ShowDialog() == true)
            {
                TxtBasePath.Text = dialog.FolderName;
                LoadSystems(dialog.FolderName); // Função para preencher o TreeView
            }
        }

        private void BtnAutoDetect_Click(object sender, RoutedEventArgs e)
        {
            var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Removable);

            foreach (var drive in drives)
            {
                // Verifica se existem as pastas principais do TrimUI
                if (Directory.Exists(Path.Combine(drive.Name, "Emus")) &&
                    Directory.Exists(Path.Combine(drive.Name, "Roms")))
                {
                    TxtBasePath.Text = drive.Name;
                    LoadSystems(drive.Name);
                    return;
                }
            }
            MessageBox.Show("Cartão TrimUI não encontrado automaticamente. Use o botão '...'");
        }
        private void LoadImages(SelectionChangedEventArgs e)
        {
            if (DtgGames.SelectedItem is GameItem selectedGame &&
                !string.IsNullOrEmpty(currentBasePath) &&
                !string.IsNullOrEmpty(currentSystemName))
            {
                try
                {
                    // Limpar imagens anteriores
                    ClearImages();

                    // Tentar carregar a imagem principal
                    if (!string.IsNullOrEmpty(selectedGame.ImgPath))
                    {
                        string imageFullPath = GetFullImagePath(selectedGame.ImgPath);

                        if (File.Exists(imageFullPath))
                        {
                            LoadImageIntoControl(MainImage, imageFullPath);
                            TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Imagem carregada: {Path.GetFileName(imageFullPath)}";
                        }
                        else
                        {
                            TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Imagem não encontrada: {imageFullPath}";
                            SetPlaceholderImage(MainImage);
                        }
                    }
                    else
                    {
                        TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Nenhum caminho de imagem disponível";
                        SetPlaceholderImage(MainImage);
                    }

                    // Carregar thumbnails (exemplo: imagens relacionadas)
                    LoadRelatedThumbnails(selectedGame);
                }
                catch (Exception ex)
                {
                    TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Erro ao carregar imagens: {ex.Message}";
                    SetPlaceholderImage(MainImage);
                }
            }
        }
        // --- MÉTODO AUXILIAR: Obtém o caminho completo da imagem ---
        private string GetFullImagePath(string relativeImagePath)
        {
            // Se a imagem já está em um caminho relativo a partir de Roms ou Imgs
            if (relativeImagePath.StartsWith("Roms/") || relativeImagePath.StartsWith("Imgs/"))
            {
                return Path.Combine(currentBasePath, relativeImagePath);
            }

            // Se for um caminho relativo ao sistema
            return Path.Combine(currentBasePath, "Roms", currentSystemName,
                Path.GetFileName(relativeImagePath));
        }

        // --- MÉTODO AUXILIAR: Carrega imagem em um controle Image ---
        private void LoadImageIntoControl(Image imageControl, string imagePath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(imagePath);
                bitmap.EndInit();
                bitmap.Freeze(); // Importante para uso em múltiplas threads

                imageControl.Source = bitmap;
            }
            catch (Exception ex)
            {
                TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Erro ao carregar {Path.GetFileName(imagePath)}: {ex.Message}";
                SetPlaceholderImage(imageControl);
            }
        }

        // --- MÉTODO AUXILIAR: Define imagem placeholder ---
        private void SetPlaceholderImage(Image imageControl)
        {
            imageControl.Source = new BitmapImage(
                new Uri("https://via.placeholder.com/200x150?text=No+Image"));
        }

        // --- MÉTODO AUXILIAR: Limpa todas as imagens ---
        private void ClearImages()
        {
            MainImage.Source = null;
            Thumbnail1.Source = null;
            Thumbnail2.Source = null;
            Thumbnail3.Source = null;
            Thumbnail4.Source = null;
        }

        // --- MÉTODO AUXILIAR: Carrega thumbnails relacionadas ---
        private void LoadRelatedThumbnails(GameItem selectedGame)
        {
            try
            {
                // Exemplo: Carrega outras imagens do mesmo diretório
                if (!string.IsNullOrEmpty(selectedGame.ImgPath))
                {
                    string imageDir = Path.GetDirectoryName(GetFullImagePath(selectedGame.ImgPath));

                    if (Directory.Exists(imageDir))
                    {
                        var imageFiles = Directory.GetFiles(imageDir, "*.png")
                            .Concat(Directory.GetFiles(imageDir, "*.jpg"))
                            .Concat(Directory.GetFiles(imageDir, "*.jpeg"))
                            .Take(4) // Máximo 4 thumbnails
                            .ToList();

                        Image[] thumbnails = { Thumbnail1, Thumbnail2, Thumbnail3, Thumbnail4 };

                        for (int i = 0; i < thumbnails.Length; i++)
                        {
                            if (i < imageFiles.Count)
                            {
                                LoadImageIntoControl(thumbnails[i], imageFiles[i]);
                            }
                            else
                            {
                                thumbnails[i].Source = null;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TxtLog.Text += $"\n[{DateTime.Now:HH:mm:ss}] Erro ao carregar thumbnails: {ex.Message}";
            }
        }
        private void DtgGames_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadImages(e);
        }

    }
}