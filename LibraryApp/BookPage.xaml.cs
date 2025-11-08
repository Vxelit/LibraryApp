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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LibraryApp
{
	/// <summary>
	/// Логика взаимодействия для BookPage.xaml
	/// </summary>
	public partial class BookPage : Page
	{


		public BookPage()
		{
			InitializeComponent();

			UpdateComboFilter();
			UpdateLiterature();

            ComboSort.SelectedIndex = 0;

        }

		private void UpdateLiterature()
		{
			var currentLiterature = LibraryDBEntities.GetContext().Literature.ToList();

			LiteratureListView.ItemsSource = currentLiterature.ToList();


			if (ComboFilter.SelectedIndex > 0 
				&& ComboFilter.SelectedItem != null 
				&& ComboFilter.SelectedItem.GetType().GetProperty("GenreId") != null)
			{
				dynamic item = ComboFilter.SelectedItem;
				int genreId = item.GenreId;
				currentLiterature = currentLiterature.Where(p => p.ID_Genre == genreId).ToList();
			}

			currentLiterature = currentLiterature.Where(p => p.Title
				.ToLower()
				.Contains(TBoxSearch.Text.ToLower()
				))
				.ToList();

			switch (ComboSort.SelectedIndex)
			{
				case 1:
					currentLiterature = currentLiterature
						.OrderBy(p => p.Title).ToList();
					break;
				case 2:
					currentLiterature = currentLiterature
						.OrderByDescending(p => p.Title).ToList();
					break;

			}

			LiteratureListView.ItemsSource = currentLiterature.ToList();

			TBCount.Text = "Записей: " + currentLiterature.Count.ToString();
			TBAllRecords.Text = " из " + LibraryDBEntities.GetContext()
				.Literature
				.Count()
				.ToString();


		}

		private void DeleteBtn_Click(object sender, RoutedEventArgs e)
		{
			var currentLiterature = (sender as Button)
				.DataContext as Literature;

			var currentLiteratureReadingRoom = LibraryDBEntities
					.GetContext()
					.ReadingRoom_Literature
					.ToList();
			currentLiteratureReadingRoom = currentLiteratureReadingRoom
				.Where(p => p.ID_Literature == currentLiterature.ID_Literature)
				.ToList();

			if (currentLiteratureReadingRoom.Count != 0)
			{
				MessageBox.Show(
					"Невозможно выполнить удаление, так как экземпляр данной книги есть в библиотеке"
				);
			}
			else
			{
				if (MessageBox.Show(
					"Вы точно хотите выполнить удаление?", 
					"Внимание!", 
					MessageBoxButton.YesNo, 
					MessageBoxImage.Question) == MessageBoxResult.Yes)
				{
					try
					{
						LibraryDBEntities.GetContext()
							.Literature
							.Remove(currentLiterature);
						LibraryDBEntities
							.GetContext()
							.SaveChanges();

						UpdateLiterature();
					}
					catch (Exception ex)
					{
						MessageBox.Show(ex.Message.ToString());
					}
				}
			}

			UpdateComboFilter();
		}

		private void EditBtn_Click(object sender, RoutedEventArgs e)
		{
			Manager.MainFrame.Navigate(
				new AddEditPage((sender as Button)
				.DataContext as Literature));
		}

		private void AddButton_Click(object sender, RoutedEventArgs e)
		{
			Manager.MainFrame.Navigate(new AddEditPage(null));
		}

		private void ComboSort_SelectionChanged(
			object sender, 
			SelectionChangedEventArgs e)
		{
			UpdateLiterature();
		}

		private void ComboFilter_SelectionChanged(object sender, 
			SelectionChangedEventArgs e)
		{
			UpdateLiterature();
		}

		private void ComboSort_SelectionChanged_1(object sender, 
			SelectionChangedEventArgs e)
		{
			UpdateLiterature();
		}

		private void TBoxSearch_TextChanged(object sender, 
			TextChangedEventArgs e)
		{
			UpdateLiterature();
		}

		private void Page_IsVisibleChanged(object sender, 
			DependencyPropertyChangedEventArgs e)
		{
			if (Visibility == Visibility.Visible)
			{
				LibraryDBEntities.GetContext()
					.ChangeTracker
					.Entries()
					.ToList()
					.ForEach(p => p.Reload());
				LiteratureListView.ItemsSource = LibraryDBEntities
					.GetContext()
					.Literature
					.ToList();

				UpdateLiterature();
				UpdateComboFilter();
			}
		}

		private void UpdateComboFilter()
		{
			ComboFilter.Items.Clear();
			var genres = LibraryDBEntities.GetContext()
				.Genre
				.ToList();
			var allLiterature = LibraryDBEntities.GetContext()
				.Literature
				.ToList();

			ComboFilter.Items.Add(new
			{
				GenreName = "Все жанры",
				IsEnabled = true
			}); // Первый элемент

			foreach (var genre in genres)
			{
                bool hasLiterature = allLiterature
					.Any(l => l.ID_Genre == genre.ID_Genre);

                var genreItem = new
                {
                    GenreName = genre.GenreName,
                    IsEnabled = hasLiterature,
                    GenreId = genre.ID_Genre
                };

                ComboFilter.Items.Add(genreItem);
			}

            ComboFilter.SelectedIndex = 0;
        }
	}
}
