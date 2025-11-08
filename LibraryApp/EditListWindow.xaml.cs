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
    public partial class EditListWindow : Window
    {

        public enum ListType
        {
            Publishers,
            Genres
        }

        private ListType _listType;
        private List<object> _originalItems;
        private List<object> _currentItems;
        private object _editingItem;
        private bool _hasChanges = false;

        public EditListWindow(ListType listType)
        {
            InitializeComponent();
            _listType = listType;
            InitializeWindow();
            LoadItems();
        }

        private void InitializeWindow()
        {
            switch (_listType)
            {
                case ListType.Publishers:
                    Title = "Редактирование издателей";
                    TitleTextBlock.Text = "Редактирование списка издателей";
                    ItemNameLabel.Text = "Название издателя:";
                    break;
                case ListType.Genres:
                    Title = "Редактирование жанров";
                    TitleTextBlock.Text = "Редактирование списка жанров";
                    ItemNameLabel.Text = "Название жанра:";
                    break;
            }
        }

        private void LoadItems()
        {
            try
            {
                var context = LibraryDBEntities.GetContext();

                switch (_listType)
                {
                    case ListType.Publishers:
                        _originalItems = context.Publisher
                            .ToList()
                            .Cast<object>()
                            .ToList();
                        ItemsListBox.DisplayMemberPath = "PublisherName";
                        break;
                    case ListType.Genres:
                        _originalItems = context.Genre.ToList()
                            .Cast<object>()
                            .ToList();
                        ItemsListBox.DisplayMemberPath = "GenreName";
                        break;
                }

                _currentItems = new List<object>(_originalItems);
                ItemsListBox.ItemsSource = _currentItems;
                _hasChanges = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}");
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            _editingItem = null;
            ItemNameTextBox.Clear();
            ItemNameTextBox.Focus();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите элемент для редактирования");
                return;
            }

            _editingItem = ItemsListBox.SelectedItem;

            switch (_listType)
            {
                case ListType.Publishers:
                    ItemNameTextBox.Text = ((Publisher)_editingItem)
                        .PublisherName;
                    break;
                case ListType.Genres:
                    ItemNameTextBox.Text = ((Genre)_editingItem)
                        .GenreName;
                    break;
            }

            ItemNameTextBox.Focus();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите элемент для удаления");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить этот элемент?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                _currentItems.Remove(ItemsListBox.SelectedItem);
                RefreshListBox();
                _hasChanges = true;
                MessageBox.Show(
                    "Элемент удален из списка. Нажмите OK для сохранения в БД."
                );
            }
        }

        private void SaveItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ItemNameTextBox.Text))
            {
                MessageBox.Show("Введите название");
                return;
            }

            try
            {
                string newName = ItemNameTextBox.Text.Trim();

                bool exists = false;
                switch (_listType)
                {
                    case ListType.Publishers:
                        exists = _currentItems.Cast<Publisher>()
                            .Any(p => p.PublisherName.ToLower() == newName.ToLower() 
                            && p != _editingItem);
                        break;
                    case ListType.Genres:
                        exists = _currentItems.Cast<Genre>()
                            .Any(g => g.GenreName.ToLower() == newName.ToLower() 
                            && g != _editingItem);
                        break;
                }

                if (exists)
                {
                    MessageBox.Show(
                        "Элемент с таким названием уже существует в списке"
                    );
                    return;
                }

                if (_editingItem == null)
                {
                    switch (_listType)
                    {
                        case ListType.Publishers:
                            var newPublisher = new Publisher { PublisherName = newName };
                            _currentItems.Add(newPublisher);
                            break;
                        case ListType.Genres:
                            var newGenre = new Genre { GenreName = newName };
                            _currentItems.Add(newGenre);
                            break;
                    }
                }
                else
                {
                    switch (_listType)
                    {
                        case ListType.Publishers:
                            ((Publisher)_editingItem).PublisherName = newName;
                            break;
                        case ListType.Genres:
                            ((Genre)_editingItem).GenreName = newName;
                            break;
                    }
                }

                RefreshListBox();
                _hasChanges = true;

                ItemNameTextBox.Clear();
                _editingItem = null;

                MessageBox.Show("Изменения добавлены в список. Нажмите OK для сохранения в БД.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void RefreshListBox()
        {
            ItemsListBox.ItemsSource = null;
            ItemsListBox.ItemsSource = _currentItems;
        }

        private void SaveChangesToDatabase()
        {
            try
            {
                var context = LibraryDBEntities.GetContext();

                var addedItems = _currentItems.Except(_originalItems).ToList();
                var removedItems = _originalItems.Except(_currentItems).ToList();
                var unchangedItems = _currentItems.Intersect(_originalItems).ToList();

                foreach (var item in addedItems)
                {
                    switch (_listType)
                    {
                        case ListType.Publishers:
                            context.Publisher.Add((Publisher)item);
                            break;
                        case ListType.Genres:
                            context.Genre.Add((Genre)item);
                            break;
                    }
                }

                foreach (var item in removedItems)
                {
                    switch (_listType)
                    {
                        case ListType.Publishers:
                            context.Publisher.Remove((Publisher)item);
                            break;
                        case ListType.Genres:
                            context.Genre.Remove((Genre)item);
                            break;
                    }
                }

                context.SaveChanges();
                MessageBox.Show("Изменения успешно сохранены в базе данных");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении в БД: {ex.Message}");
                throw;
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_hasChanges)
                {
                    SaveChangesToDatabase();
                }
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить изменения: {ex.Message}");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (_hasChanges)
            {
                var result = MessageBox.Show(
                    "Есть несохраненные изменения. Вы уверены, что хотите отменить?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.No)
                {
                    return; 
                }
            }

            DialogResult = false;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_hasChanges && DialogResult != true)
            {
                var result = MessageBox.Show(
                    "Есть несохраненные изменения. Вы уверены, что хотите закрыть окно?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.No)
                {
                    e.Cancel = true;
                }
                else
                {
                    DialogResult = false;
                }
            }

            base.OnClosing(e);
        }
    }
}
