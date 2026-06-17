using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GIA_WPF_Template
{
    public partial class MainWindow : Window
    {
        private string currentRole = "Гость";
        private string currentUserName = "Гость";
        private ProductItem selectedProduct;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadDictionaries();
                ClearProductForm();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить справочники. Проверь БД GIA и строку подключения.\n" + ex.Message);
            }
        }

        private string ConnectionString
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["GIAConnection"].ConnectionString;
            }
        }

        private SqlConnection CreateConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (login == "" || password == "")
            {
                ShowWarning("Введите логин и пароль.");
                return;
            }

            try
            {
                using (SqlConnection connection = CreateConnection())
                {
                    connection.Open();

                    string sql = @"
                        SELECT u.Surname, u.Name, u.Patronymic, r.Name AS RoleName
                        FROM Users u
                        INNER JOIN Roles r ON r.Id = u.RoleId
                        WHERE u.Login = @Login AND u.Password = @Password";

                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Login", login);
                        command.Parameters.AddWithValue("@Password", password);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                currentUserName = BuildFullName(reader);
                                currentRole = reader["RoleName"].ToString();
                                OpenProductsPanel();
                            }
                            else
                            {
                                ShowError("Пользователь не найден. Проверь логин и пароль.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("Ошибка авторизации.\n" + ex.Message);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            currentRole = "Гость";
            currentUserName = "Гость";
            OpenProductsPanel();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Title = "Авторизация";
            MainPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
            ProductList.ItemsSource = null;
            ClearProductForm();
        }

        private void OpenProductsPanel()
        {
            Title = "Список товаров";
            LoginPanel.Visibility = Visibility.Collapsed;
            MainPanel.Visibility = Visibility.Visible;
            RoleText.Text = "Роль: " + currentRole;
            UserNameText.Text = currentUserName;
            FilterPanel.Visibility = CanUseFilter() ? Visibility.Visible : Visibility.Collapsed;
            EditPanel.Visibility = IsAdmin() ? Visibility.Visible : Visibility.Collapsed;
            SearchBox.Text = "";
            SupplierFilterBox.SelectedIndex = 0;
            SortBox.SelectedIndex = 0;
            LoadProducts();
        }

        private bool CanUseFilter()
        {
            return currentRole == "Менеджер" || currentRole == "Администратор";
        }

        private bool IsAdmin()
        {
            return currentRole == "Администратор";
        }

        private string BuildFullName(SqlDataReader reader)
        {
            string surname = reader["Surname"].ToString();
            string name = reader["Name"].ToString();
            string patronymic = reader["Patronymic"].ToString();
            return (surname + " " + name + " " + patronymic).Trim();
        }

        private void LoadDictionaries()
        {
            LoadComboBox(CategoryBox, "SELECT Id, Name FROM Categories ORDER BY Name");
            LoadComboBox(ManufacturerBox, "SELECT Id, Name FROM Manufacturers ORDER BY Name");
            LoadComboBox(SupplierBox, "SELECT Id, Name FROM Suppliers ORDER BY Name");
            LoadComboBox(UnitBox, "SELECT Id, Name FROM Units ORDER BY Name");
            LoadSupplierFilter();
        }

        private void LoadComboBox(ComboBox comboBox, string sql)
        {
            List<DictionaryItem> items = new List<DictionaryItem>();

            using (SqlConnection connection = CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new DictionaryItem
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"].ToString()
                            });
                        }
                    }
                }
            }

            comboBox.ItemsSource = items;

            if (items.Count > 0)
            {
                comboBox.SelectedIndex = 0;
            }
        }

        private void LoadSupplierFilter()
        {
            List<DictionaryItem> items = new List<DictionaryItem>();
            items.Add(new DictionaryItem { Id = 0, Name = "Все поставщики" });

            using (SqlConnection connection = CreateConnection())
            {
                connection.Open();

                string sql = "SELECT Id, Name FROM Suppliers ORDER BY Name";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new DictionaryItem
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"].ToString()
                            });
                        }
                    }
                }
            }

            SupplierFilterBox.ItemsSource = items;
            SupplierFilterBox.SelectedIndex = 0;
        }

        private void LoadProducts()
        {
            try
            {
                List<ProductItem> products = new List<ProductItem>();

                using (SqlConnection connection = CreateConnection())
                {
                    connection.Open();

                    string sql = @"
                        SELECT p.Id, p.Article, p.Name, p.CategoryId, c.Name AS Category,
                               p.Description, p.ManufacturerId, m.Name AS Manufacturer,
                               p.SupplierId, s.Name AS Supplier, p.Price,
                               p.UnitId, u.Name AS Unit, p.Quantity, p.Discount, p.ImagePath,
                               CAST(p.Price * (100 - p.Discount) / 100.0 AS DECIMAL(10,2)) AS FinalPrice
                        FROM Products p
                        INNER JOIN Categories c ON c.Id = p.CategoryId
                        INNER JOIN Manufacturers m ON m.Id = p.ManufacturerId
                        INNER JOIN Suppliers s ON s.Id = p.SupplierId
                        INNER JOIN Units u ON u.Id = p.UnitId
                        WHERE 1 = 1";

                    string search = SearchBox.Text.Trim();
                    int supplierId = GetSelectedId(SupplierFilterBox);

                    if (CanUseFilter() && search != "")
                    {
                        sql += @" AND (
                            p.Article LIKE @Search OR p.Name LIKE @Search OR p.Description LIKE @Search OR
                            c.Name LIKE @Search OR m.Name LIKE @Search OR s.Name LIKE @Search OR u.Name LIKE @Search)";
                    }

                    if (CanUseFilter() && supplierId > 0)
                    {
                        sql += " AND p.SupplierId = @SupplierId";
                    }

                    sql += GetOrderSql();

                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        if (CanUseFilter() && search != "")
                        {
                            command.Parameters.AddWithValue("@Search", "%" + search + "%");
                        }

                        if (CanUseFilter() && supplierId > 0)
                        {
                            command.Parameters.AddWithValue("@SupplierId", supplierId);
                        }

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                products.Add(ReadProduct(reader));
                            }
                        }
                    }
                }

                ProductList.ItemsSource = products;
                CountText.Text = products.Count + " товаров";
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить товары.\n" + ex.Message);
            }
        }

        private string GetOrderSql()
        {
            ComboBoxItem item = SortBox.SelectedItem as ComboBoxItem;
            string tag = item == null ? "none" : item.Tag.ToString();

            if (!CanUseFilter())
            {
                return " ORDER BY p.Id";
            }

            if (tag == "qty_asc")
            {
                return " ORDER BY p.Quantity ASC";
            }

            if (tag == "qty_desc")
            {
                return " ORDER BY p.Quantity DESC";
            }

            return " ORDER BY p.Id";
        }

        private ProductItem ReadProduct(SqlDataReader reader)
        {
            decimal price = Convert.ToDecimal(reader["Price"]);
            decimal finalPrice = Convert.ToDecimal(reader["FinalPrice"]);
            int quantity = Convert.ToInt32(reader["Quantity"]);
            int discount = Convert.ToInt32(reader["Discount"]);
            string imagePath = reader["ImagePath"] == DBNull.Value ? "Resources\\picture.png" : reader["ImagePath"].ToString();

            ProductItem product = new ProductItem();
            product.Id = Convert.ToInt32(reader["Id"]);
            product.Article = reader["Article"].ToString();
            product.Name = reader["Name"].ToString();
            product.CategoryId = Convert.ToInt32(reader["CategoryId"]);
            product.Category = reader["Category"].ToString();
            product.Description = reader["Description"].ToString();
            product.ManufacturerId = Convert.ToInt32(reader["ManufacturerId"]);
            product.Manufacturer = reader["Manufacturer"].ToString();
            product.SupplierId = Convert.ToInt32(reader["SupplierId"]);
            product.Supplier = reader["Supplier"].ToString();
            product.Price = price;
            product.UnitId = Convert.ToInt32(reader["UnitId"]);
            product.Unit = reader["Unit"].ToString();
            product.Quantity = quantity;
            product.Discount = discount;
            product.ImagePath = imagePath;
            product.ImageFullPath = GetImageFullPath(imagePath);
            product.FinalPrice = finalPrice;
            product.PriceText = price.ToString("0.00") + " руб.";
            product.FinalPriceText = finalPrice.ToString("0.00") + " руб.";
            product.DiscountText = "Скидка: " + discount + "%";
            product.RowBackground = GetRowBackground(quantity, discount);
            return product;
        }

        private string GetRowBackground(int quantity, int discount)
        {
            if (quantity == 0)
            {
                return "#B0E0E6";
            }

            if (discount > 15)
            {
                return "#2E8B57";
            }

            return "#FFFFFF";
        }

        private string GetImageFullPath(string imagePath)
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string fullPath = Path.Combine(basePath, imagePath ?? "");

            if (File.Exists(fullPath))
            {
                return fullPath;
            }

            return Path.Combine(basePath, "Resources", "picture.png");
        }

        private int GetSelectedId(ComboBox comboBox)
        {
            if (comboBox.SelectedValue == null)
            {
                return 0;
            }

            return Convert.ToInt32(comboBox.SelectedValue);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (MainPanel != null && MainPanel.Visibility == Visibility.Visible)
            {
                LoadProducts();
            }
        }

        private void SupplierFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainPanel != null && MainPanel.Visibility == Visibility.Visible)
            {
                LoadProducts();
            }
        }

        private void SortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainPanel != null && MainPanel.Visibility == Visibility.Visible)
            {
                LoadProducts();
            }
        }

        private void ProductList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            selectedProduct = ProductList.SelectedItem as ProductItem;

            if (selectedProduct != null && IsAdmin())
            {
                FillProductForm(selectedProduct);
            }
        }

        private void FillProductForm(ProductItem product)
        {
            ProductIdBox.Text = product.Id.ToString();
            ArticleBox.Text = product.Article;
            ProductNameBox.Text = product.Name;
            CategoryBox.SelectedValue = product.CategoryId;
            DescriptionBox.Text = product.Description;
            ManufacturerBox.SelectedValue = product.ManufacturerId;
            SupplierBox.SelectedValue = product.SupplierId;
            PriceBox.Text = product.Price.ToString("0.00");
            UnitBox.SelectedValue = product.UnitId;
            QuantityBox.Text = product.Quantity.ToString();
            DiscountBox.Text = product.Discount.ToString();
            ImagePathBox.Text = product.ImagePath;
            EditImage.Source = new BitmapImage(new Uri(product.ImageFullPath));
        }

        private void ClearProductForm()
        {
            ProductIdBox.Text = "";
            ArticleBox.Text = "";
            ProductNameBox.Text = "";
            DescriptionBox.Text = "";
            PriceBox.Text = "";
            QuantityBox.Text = "";
            DiscountBox.Text = "0";
            ImagePathBox.Text = "Resources\\picture.png";
            selectedProduct = null;

            if (CategoryBox.Items.Count > 0)
            {
                CategoryBox.SelectedIndex = 0;
            }

            if (ManufacturerBox.Items.Count > 0)
            {
                ManufacturerBox.SelectedIndex = 0;
            }

            if (SupplierBox.Items.Count > 0)
            {
                SupplierBox.SelectedIndex = 0;
            }

            if (UnitBox.Items.Count > 0)
            {
                UnitBox.SelectedIndex = 0;
            }

            string imagePath = GetImageFullPath("Resources\\picture.png");

            if (File.Exists(imagePath))
            {
                EditImage.Source = new BitmapImage(new Uri(imagePath));
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearProductForm();
            ProductList.SelectedItem = null;
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            SaveProduct(true);
        }

        private void SaveProductButton_Click(object sender, RoutedEventArgs e)
        {
            bool isNew = ProductIdBox.Text.Trim() == "";
            SaveProduct(isNew);
        }

        private void SaveProduct(bool isNew)
        {
            if (!ValidateProduct(out decimal price, out int quantity, out int discount))
            {
                return;
            }

            string oldImagePath = selectedProduct == null ? "" : selectedProduct.ImagePath;
            string newImagePath = ImagePathBox.Text.Trim();

            try
            {
                using (SqlConnection connection = CreateConnection())
                {
                    connection.Open();

                    string sql;

                    if (isNew)
                    {
                        sql = @"
                            INSERT INTO Products
                            (Article, Name, CategoryId, Description, ManufacturerId, SupplierId, Price, UnitId, Quantity, Discount, ImagePath)
                            VALUES
                            (@Article, @Name, @CategoryId, @Description, @ManufacturerId, @SupplierId, @Price, @UnitId, @Quantity, @Discount, @ImagePath)";
                    }
                    else
                    {
                        sql = @"
                            UPDATE Products SET
                                Article = @Article,
                                Name = @Name,
                                CategoryId = @CategoryId,
                                Description = @Description,
                                ManufacturerId = @ManufacturerId,
                                SupplierId = @SupplierId,
                                Price = @Price,
                                UnitId = @UnitId,
                                Quantity = @Quantity,
                                Discount = @Discount,
                                ImagePath = @ImagePath
                            WHERE Id = @Id";
                    }

                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        if (!isNew)
                        {
                            command.Parameters.AddWithValue("@Id", Convert.ToInt32(ProductIdBox.Text));
                        }

                        AddProductParameters(command, price, quantity, discount);
                        command.ExecuteNonQuery();
                    }
                }

                DeleteOldImage(oldImagePath, newImagePath);
                LoadProducts();
                ClearProductForm();
                ShowInfo("Данные товара сохранены.");
            }
            catch (SqlException ex)
            {
                ShowError("Не удалось сохранить товар. Возможно, такой артикул уже есть в базе.\n" + ex.Message);
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить товар.\n" + ex.Message);
            }
        }

        private void AddProductParameters(SqlCommand command, decimal price, int quantity, int discount)
        {
            command.Parameters.AddWithValue("@Article", ArticleBox.Text.Trim());
            command.Parameters.AddWithValue("@Name", ProductNameBox.Text.Trim());
            command.Parameters.AddWithValue("@CategoryId", GetSelectedId(CategoryBox));
            command.Parameters.AddWithValue("@Description", DescriptionBox.Text.Trim());
            command.Parameters.AddWithValue("@ManufacturerId", GetSelectedId(ManufacturerBox));
            command.Parameters.AddWithValue("@SupplierId", GetSelectedId(SupplierBox));
            command.Parameters.AddWithValue("@Price", price);
            command.Parameters.AddWithValue("@UnitId", GetSelectedId(UnitBox));
            command.Parameters.AddWithValue("@Quantity", quantity);
            command.Parameters.AddWithValue("@Discount", discount);
            command.Parameters.AddWithValue("@ImagePath", ImagePathBox.Text.Trim());
        }

        private bool ValidateProduct(out decimal price, out int quantity, out int discount)
        {
            price = 0;
            quantity = 0;
            discount = 0;

            if (ArticleBox.Text.Trim() == "" || ProductNameBox.Text.Trim() == "")
            {
                ShowWarning("Заполните артикул и наименование товара.");
                return false;
            }

            if (!TryParseDecimal(PriceBox.Text, out price) || price < 0)
            {
                ShowWarning("Цена должна быть числом и не может быть отрицательной.");
                return false;
            }

            if (!int.TryParse(QuantityBox.Text, out quantity) || quantity < 0)
            {
                ShowWarning("Количество должно быть целым числом и не может быть отрицательным.");
                return false;
            }

            if (!int.TryParse(DiscountBox.Text, out discount) || discount < 0 || discount > 100)
            {
                ShowWarning("Скидка должна быть целым числом от 0 до 100.");
                return false;
            }

            return true;
        }

        private bool TryParseDecimal(string value, out decimal result)
        {
            value = value.Replace('.', ',');
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out result);
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductIdBox.Text.Trim() == "")
            {
                ShowWarning("Выберите товар для удаления.");
                return;
            }

            int productId = Convert.ToInt32(ProductIdBox.Text);

            if (MessageBox.Show("Удалить выбранный товар?", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (SqlConnection connection = CreateConnection())
                {
                    connection.Open();

                    if (ProductInOrder(connection, productId))
                    {
                        ShowError("Удаление запрещено. Этот товар уже находится в заказе.");
                        return;
                    }

                    string imagePath = ImagePathBox.Text.Trim();

                    using (SqlCommand command = new SqlCommand("DELETE FROM Products WHERE Id = @Id", connection))
                    {
                        command.Parameters.AddWithValue("@Id", productId);
                        command.ExecuteNonQuery();
                    }

                    DeleteOldImage(imagePath, "");
                }

                LoadProducts();
                ClearProductForm();
                ShowInfo("Товар удален.");
            }
            catch (Exception ex)
            {
                ShowError("Не удалось удалить товар.\n" + ex.Message);
            }
        }

        private bool ProductInOrder(SqlConnection connection, int productId)
        {
            using (SqlCommand command = new SqlCommand("SELECT COUNT(*) FROM OrderItems WHERE ProductId = @ProductId", connection))
            {
                command.Parameters.AddWithValue("@ProductId", productId);
                int count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }

        private void ChooseImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp";

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string relativePath = SaveImageToResources(dialog.FileName);
                    ImagePathBox.Text = relativePath;
                    EditImage.Source = new BitmapImage(new Uri(GetImageFullPath(relativePath)));
                }
                catch (Exception ex)
                {
                    ShowError("Не удалось загрузить изображение.\n" + ex.Message);
                }
            }
        }

        private string SaveImageToResources(string sourcePath)
        {
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
            Directory.CreateDirectory(resourcesFolder);

            string fileName = "product_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".png";
            string resultPath = Path.Combine(resourcesFolder, fileName);

            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(sourcePath);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();

            DrawingVisual visual = new DrawingVisual();

            using (DrawingContext context = visual.RenderOpen())
            {
                context.DrawRectangle(Brushes.White, null, new Rect(0, 0, 300, 200));
                context.DrawImage(image, new Rect(0, 0, 300, 200));
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (FileStream stream = new FileStream(resultPath, FileMode.Create))
            {
                encoder.Save(stream);
            }

            return "Resources\\" + fileName;
        }

        private void DeleteOldImage(string oldImagePath, string newImagePath)
        {
            if (string.IsNullOrWhiteSpace(oldImagePath))
            {
                return;
            }

            if (oldImagePath == "Resources\\picture.png")
            {
                return;
            }

            if (oldImagePath == newImagePath)
            {
                return;
            }

            string fullPath = GetImageFullPath(oldImagePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        private void ShowError(string text)
        {
            MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void ShowWarning(string text)
        {
            MessageBox.Show(text, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ShowInfo(string text)
        {
            MessageBox.Show(text, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
