using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace LibraryApp
{
    public partial class EditAuthorsWindow : Window
    {
        public List<Author> SelectedAuthors { get; private set; }
        private List<Author> _allAuthors;
        private List<Author> _initialSelectedAuthors;
        private List<Author> _availableAuthors;
        private bool isDeleteFromDB = false;

        public EditAuthorsWindow(List<Author> currentAuthors)
        {
            InitializeComponent();

            _initialSelectedAuthors = currentAuthors ?? new List<Author>();
            SelectedAuthors = new List<Author>(_initialSelectedAuthors);

            LoadAuthors();
            UpdateAvailableAuthors();
            UpdateSelectedAuthorsList();
        }

        private void LoadAuthors()
        {
            try
            {
                _allAuthors = LibraryDBEntities.GetContext().Author
                    .OrderBy(a => a.LastName)
                    .ThenBy(a => a.FirstName)
                    .ThenBy(a => a.MiddleName)
                    .ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке авторов: {ex.Message}");
                _allAuthors = new List<Author>();
            }
        }

        private void UpdateAvailableAuthors()
        {
            _availableAuthors = _allAuthors
                .Where(a => !SelectedAuthors.Any(sa => sa.ID_Author == a.ID_Author))
                .ToList();

            SearchAuthorComboBox.ItemsSource = _availableAuthors;
        }

        private void UpdateSelectedAuthorsList()
        {
            SelectedAuthorsListBox.ItemsSource = null;
            SelectedAuthorsListBox.ItemsSource = SelectedAuthors;
            UpdateAvailableAuthors();
        }

        private void SearchAuthorComboBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddAuthorButton_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                SearchAuthorComboBox.SelectedIndex = -1;
                SearchAuthorComboBox.Text = "";
                isDeleteFromDB = false;
                RemoveAuthorButton.Content = "Удалить";
                RemoveAuthorButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#32cd33"));
            }
        }

        private void AddAuthorButton_Click(object sender, RoutedEventArgs e)
        {
            if (SearchAuthorComboBox.SelectedItem is Author selectedAuthor)
            {
                AddAuthorToList(selectedAuthor);
            }
            else if (!string.IsNullOrWhiteSpace(SearchAuthorComboBox.Text))
            {
                var searchText = SearchAuthorComboBox.Text.Trim().ToLower();
                var foundAuthor = _availableAuthors
                    .FirstOrDefault(a => a.FullName.ToLower().Contains(searchText));

                if (foundAuthor != null)
                {
                    AddAuthorToList(foundAuthor);
                }
                else
                {
                    MessageBox.Show(
                        "Автор не найден. Проверьте правильность ввода или создайте нового автора."
                    );
                    SuggestCreateNewAuthor(searchText);
                }
            }
            else
            {
                MessageBox.Show("Введите ФИО автора или выберите из списка");
            }
        }

        private void SuggestCreateNewAuthor(string searchText)
        {
            var names = searchText.Split(' ');
            if (names.Length >= 2)
            {
                var result = MessageBox.Show(
                    $"Хотите создать нового автора: {searchText}?",
                    "Создание нового автора",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    NewLastNameTextBox.Text = names[0];
                    NewFirstNameTextBox.Text = names[1];
                    if (names.Length > 2)
                    {
                        NewPatronymicTextBox.Text = string.Join(" ", names.Skip(2));
                    }
                    AddNewAuthorButton.Focus();
                }
            }
        }

        private void AddAuthorToList(Author author)
        {
            if (SelectedAuthors.Any(a => a.ID_Author == author.ID_Author))
            {
                MessageBox.Show("Этот автор уже добавлен в список");
                return;
            }

            SelectedAuthors.Add(author);
            UpdateSelectedAuthorsList();

            SearchAuthorComboBox.SelectedIndex = -1;
            SearchAuthorComboBox.Text = "";
            SearchAuthorComboBox.Focus();
        }

        private void RemoveAuthorButton_Click(object sender, RoutedEventArgs e)
        {
            if (isDeleteFromDB && SearchAuthorComboBox.SelectedItem is Author selectedAuthor)
            {
                var context = LibraryDBEntities.GetContext();

                bool hasLiterature = context.Literature
                    .Any(l => l.Author.Any(a => a.ID_Author == selectedAuthor.ID_Author));

                if (hasLiterature)
                {
                    MessageBox.Show(
                        "Невозможно удалить автора, так как он связан с одной или несколькими книгами.\n" +
                        "Сначала удалите все связи автора с книгами.",
                        "Ошибка удаления",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                var result = MessageBox.Show(
                    $"Вы уверены, что хотите удалить автора '{selectedAuthor.FullName}' из базы данных?\n" +
                    "Это действие нельзя отменить.",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var authorToDelete = context.Author
                            .FirstOrDefault(a => a.ID_Author == selectedAuthor.ID_Author);

                        if (authorToDelete != null)
                        {
                            context.Author.Remove(authorToDelete);
                            context.SaveChanges();

                            LoadAuthors();
                            UpdateAvailableAuthors();

                            MessageBox.Show("Автор успешно удален из базы данных");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении автора: {ex.Message}");
                    }
                }
            }
            else
            {
                if (SelectedAuthorsListBox.SelectedItem is Author selectedAuthorLB)
                {
                    SelectedAuthors.Remove(selectedAuthorLB);
                    UpdateSelectedAuthorsList();
                }
                else
                {
                    MessageBox.Show("Выберите автора для удаления");
                }
            }

        }

        private void AddNewAuthorButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NewLastNameTextBox.Text) ||
                    string.IsNullOrWhiteSpace(NewFirstNameTextBox.Text))
                {
                    MessageBox.Show("Заполните фамилию и имя автора");
                    return;
                }

                var existingAuthor = _allAuthors.FirstOrDefault(a =>
                    a.LastName.ToLower() == NewLastNameTextBox.Text.Trim().ToLower() &&
                    a.FirstName.ToLower() == NewFirstNameTextBox.Text.Trim().ToLower() &&
                    (string.IsNullOrEmpty(a.MiddleName) ? "" : a.MiddleName.ToLower()) ==
                    (string.IsNullOrEmpty(NewPatronymicTextBox.Text) ? "" : NewPatronymicTextBox.Text.Trim().ToLower()));

                if (existingAuthor != null)
                {
                    MessageBox.Show("Такой автор уже существует в базе данных");
                    return;
                }

                var newAuthor = new Author
                {
                    LastName = NewLastNameTextBox.Text.Trim(),
                    FirstName = NewFirstNameTextBox.Text.Trim(),
                    MiddleName = NewPatronymicTextBox.Text?.Trim() ?? ""
                };

                var context = LibraryDBEntities.GetContext();
                context.Author.Add(newAuthor);
                context.SaveChanges();

                LoadAuthors();

                SelectedAuthors.Add(newAuthor);
                UpdateSelectedAuthorsList();

                NewLastNameTextBox.Clear();
                NewFirstNameTextBox.Clear();
                NewPatronymicTextBox.Clear();

                MessageBox.Show("Новый автор успешно создан и добавлен к книге");

                SearchAuthorComboBox.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании автора: {ex.Message}");
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!SelectedAuthors.Any())
            {
                MessageBox.Show("Добавьте хотя бы одного автора");
                return;
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            SelectedAuthors = new List<Author>(_initialSelectedAuthors);
            DialogResult = false;
            Close();
        }

        private void SearchAuthorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            isDeleteFromDB = (SearchAuthorComboBox.SelectedItem != null);

            if (isDeleteFromDB)
            {
                RemoveAuthorButton.Content = "Удалить из БД";
                RemoveAuthorButton.Background = Brushes.LightCoral;
            }
            else
            {
                RemoveAuthorButton.Content = "Удалить";
                RemoveAuthorButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#32cd33"));
            }
        }
    }
}