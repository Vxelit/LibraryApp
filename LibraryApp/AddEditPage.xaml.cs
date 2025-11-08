using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static LibraryApp.EditListWindow;

namespace LibraryApp
{
    public partial class AddEditPage : Page
    {

        private class ComboItem
        {
            public object Value { get; set; }
            public string DisplayName { get; set; }
            public int Id { get; set; }
        }

        private Literature _currentLiterature = new Literature();

        private bool isNew = true;
        private List<Author> _selectedAuthors;

        public AddEditPage(Literature literature)
        {
            InitializeComponent();


            if (literature == null)
            {
                IdTB.Visibility = Visibility.Hidden;
                IdTBox.Visibility = Visibility.Hidden;
            }
            else
            {
                _currentLiterature = literature;
                isNew = false;
            }


            DataContext = _currentLiterature;

            LoadSelectedAuthors();
            LoadPublishers();
            LoadGenres();


        }

        private void LoadSelectedAuthors()
        {

            if (_currentLiterature.Author != null 
                && _currentLiterature.Author.Any())
            {
                _selectedAuthors = _currentLiterature.Author.ToList();
            }
            else
            {
                _selectedAuthors = new List<Author>();
            }


            SelectedAuthorsListBox.ItemsSource = _selectedAuthors;
        }

        private void LoadPublishers()
        {
            ComboPublisher.Items.Clear();
            var publishers = LibraryDBEntities.GetContext().Publisher.ToList();

            foreach (var publisher in publishers)
            {
                ComboPublisher.Items.Add(new ComboItem
                {
                    Value = publisher,
                    DisplayName = publisher.PublisherName,
                    Id = publisher.ID_Publisher
                });
            }

            ComboPublisher.Items.Add(new ComboItem
            {
                Value = null,
                DisplayName = "Редактировать...",
                Id = 0
            });

            if (_currentLiterature.Publisher != null)
            {
                var selectedItem = ComboPublisher.Items
                    .OfType<ComboItem>()
                    .FirstOrDefault(item => 
                        item.Value == _currentLiterature.Publisher
                    );
                if (selectedItem != null)
                {
                    ComboPublisher.SelectedItem = selectedItem;
                }
            }
            else if (_currentLiterature.ID_Publisher > 0)
            {
                var selectedItem = ComboPublisher.Items
                    .OfType<ComboItem>()
                    .FirstOrDefault(item => 
                        item.Id == _currentLiterature.ID_Publisher
                    );
                if (selectedItem != null)
                {
                    ComboPublisher.SelectedItem = selectedItem;
                }
            }
            else
            {
                ComboPublisher.SelectedIndex = 0;
            }

        }


        private void PhotoPathButton_Click(object sender, RoutedEventArgs e)
        {

            string projectDirectory = GetProjectRootDirectory();
            string clientsFolderPath = System.IO
                .Path.Combine(projectDirectory, "books");

            if (!Directory.Exists(clientsFolderPath))
            {
                Directory.CreateDirectory(clientsFolderPath);
            }

            OpenFileDialog myOpenFileDialog = new OpenFileDialog
            {
                InitialDirectory = clientsFolderPath
            };

            if (myOpenFileDialog.ShowDialog() == true)
            {
                string selectedFilePath = myOpenFileDialog.FileName;

                _currentLiterature.Image = System.IO
                    .Path
                    .Combine(
                        "books", 
                        System.IO.Path.GetFileName(selectedFilePath)
                    );

                LiteratureImage.Source = 
                    new BitmapImage(new Uri(selectedFilePath));
            }
        }

        private string GetProjectRootDirectory()
        {
            string exePath = 
                System.Reflection.Assembly.GetExecutingAssembly().Location;

            return System.IO.Path.GetDirectoryName(
                System.IO.Path.GetDirectoryName(System
                    .IO.Path
                    .GetDirectoryName(exePath)
                )
            );
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {

            try
            {

                StringBuilder errors = new StringBuilder();
                
                if (string.IsNullOrWhiteSpace(_currentLiterature.Title))
                {
                    errors.AppendLine("Введите название литературы");

                }

                if (!_selectedAuthors.Any())
                {
                    errors.AppendLine("Добавьте хотя бы одного автора");
                }

                if (_currentLiterature.ID_Publisher == 0)
                {
                    errors.AppendLine("Выберите издателя");
                }

                if (_currentLiterature.ID_Genre == 0)
                {
                    errors.AppendLine("Выберите жанр");
                }

                if (_currentLiterature.PublishYear == 0
                     || _currentLiterature.PublishYear.ToString()
                            .Any(char.IsLetter))
                {
                    errors.AppendLine("Укажите корректный год издания");
                }

                if (_currentLiterature.PagesCount.HasValue)
                {
                    if (_currentLiterature.PagesCount.ToString().Any(char.IsLetter))
                    {
                        errors.AppendLine(
                            "Количество страниц должно содержать только цифры"
                        );
                    }

                    if (_currentLiterature.PagesCount <= 0)
                    {
                        errors.AppendLine(
                            "Количество страниц должно быть положительным числом"
                        );
                    }
                }

                if (errors.Length > 0)
                {
                    MessageBox.Show(errors.ToString());
                    return;
                }

                _currentLiterature.Author.Clear();
                foreach (var author in _selectedAuthors)
                {
                    _currentLiterature.Author.Add(author);
                }

                var context = LibraryDBEntities.GetContext();
                if (_currentLiterature.ID_Literature == 0)
                {
                    context.Literature.Add(_currentLiterature);
                }

                context.SaveChanges();
                MessageBox.Show("Данные успешно сохранены");
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }

        private void EditAuthorsButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditAuthorsWindow(_selectedAuthors)
            {
                Owner = Window.GetWindow(this)
            };

            if (editWindow.ShowDialog() == true)
            {
                _selectedAuthors = editWindow.SelectedAuthors;
                SelectedAuthorsListBox.ItemsSource = _selectedAuthors;
            }
        }

        private void LoadGenres()
        {
            ComboGenre.Items.Clear();
            var genres = LibraryDBEntities.GetContext().Genre.ToList();

            foreach (var genre in genres)
            {
                ComboGenre.Items.Add(new ComboItem
                {
                    Value = genre,
                    DisplayName = genre.GenreName,
                    Id = genre.ID_Genre
                });
            }

            ComboGenre.Items.Add(new ComboItem
            {
                Value = null,
                DisplayName = "Редактировать...",
                Id = 0
            });

            ComboGenre.DisplayMemberPath = "DisplayName";

            if (_currentLiterature.Genre != null)
            {
                var selectedItem = ComboGenre.Items
                    .OfType<ComboItem>()
                    .FirstOrDefault(item => 
                        item.Value == _currentLiterature.Genre
                    );
                if (selectedItem != null)
                {
                    ComboGenre.SelectedItem = selectedItem;
                }
            }
            else if (_currentLiterature.ID_Genre > 0)
            {
                var selectedItem = ComboGenre.Items
                    .OfType<ComboItem>()
                    .FirstOrDefault(item => 
                        item.Id == _currentLiterature.ID_Genre
                    );
                if (selectedItem != null)
                {
                    ComboGenre.SelectedItem = selectedItem;
                }
            }
            else
            {
                ComboGenre.SelectedIndex = 0;
            }
        }

        private void ComboPublisher_SelectionChanged(
            object sender, 
            RoutedEventArgs e)
        {
            if (ComboPublisher.SelectedItem is ComboItem selectedItem)
            {
                if (selectedItem.Value == null)
                {
                    var editWindow = new EditListWindow(ListType.Publishers)
                    {
                        Owner = Window.GetWindow(this)
                    };

                    if (editWindow.ShowDialog() == true)
                    {
                        int currentPublisherId = 
                            _currentLiterature.ID_Publisher;

                        LoadPublishers();

                        var itemToSelect = ComboPublisher.Items
                            .OfType<ComboItem>()
                            .FirstOrDefault(item => 
                                item.Id == currentPublisherId
                            );
                        if (itemToSelect != null)
                        {
                            ComboPublisher.SelectedItem = itemToSelect;
                        }
                    }
                    else
                    {
                        var itemToSelect = ComboPublisher.Items
                            .OfType<ComboItem>()
                            .FirstOrDefault(item => 
                                item.Id == _currentLiterature.ID_Publisher
                            );
                        if (itemToSelect != null)
                        {
                            ComboPublisher.SelectedItem = itemToSelect;
                        }
                    }
                }
                else if (selectedItem.Value is Publisher selectedPublisher)
                {
                    _currentLiterature.Publisher = selectedPublisher;
                    _currentLiterature.ID_Publisher = selectedPublisher.ID_Publisher;
                }
            }

        }

        private void ComboGenre_SelectionChanged(
            object sender, 
            SelectionChangedEventArgs e)
        {

            if (ComboGenre.SelectedItem is ComboItem selectedItem)
            {
                if (selectedItem.Value == null)
                {
                    var editWindow = new EditListWindow(ListType.Genres)
                    {
                        Owner = Window.GetWindow(this)
                    };

                    if (editWindow.ShowDialog() == true)
                    {
                        int currentGenreId = _currentLiterature.ID_Genre;

                        LoadGenres();

                        var itemToSelect = ComboGenre.Items
                            .OfType<ComboItem>()
                            .FirstOrDefault(item => 
                                item.Id == currentGenreId
                            );
                        if (itemToSelect != null)
                        {
                            ComboGenre.SelectedItem = itemToSelect;
                        }
                    }
                    else
                    {
                        var itemToSelect = ComboGenre.Items
                            .OfType<ComboItem>()
                            .FirstOrDefault(item => 
                                item.Id == _currentLiterature.ID_Genre
                            );
                        if (itemToSelect != null)
                        {
                            ComboGenre.SelectedItem = itemToSelect;
                        }
                    }
                }
                else if (selectedItem.Value is Genre selectedGenre)
                {
                    _currentLiterature.Genre = selectedGenre;
                    _currentLiterature.ID_Genre = selectedGenre.ID_Genre;
                }
            }
        }
    }
}
