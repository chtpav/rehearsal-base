using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace WpfAppEI1226
{
    public partial class MainWindow : Window
    {
        private readonly DatabaseHelper dbHelper = new DatabaseHelper();
        private readonly string currentUsername;

        public MainWindow()
        {
            InitializeComponent();
        }

        public MainWindow(string username)
        {
            InitializeComponent();
            currentUsername = username;
            this.Title = $"RehearsalBaseDB — Пользователь: {currentUsername}";
        }

        private DataTable GetBookingsLookup()
        {
            return dbHelper.ExecuteQuery(@"
                SELECT b.BookingID,
                       CAST(b.BookingID AS NVARCHAR(10)) + N' — ' + c.FullName + N' (' + FORMAT(b.StartTime, 'dd.MM.yyyy HH:mm') + N')' AS DisplayInfo
                FROM dbo.Booking b
                INNER JOIN dbo.Client c ON b.ClientID = c.ClientID
                ORDER BY b.BookingID DESC");
        }

        // 1. КЛИЕНТЫ И ГРУППЫ (Client, MusicBand)

        private void LoadClientsAndBandsBtn_Click(object sender, RoutedEventArgs e)
        {
            ClientsDataGrid.ItemsSource = dbHelper.ExecuteQuery(
                "SELECT ClientID, FullName, Phone, SocialLink, DiscountPercent FROM dbo.Client ORDER BY ClientID").DefaultView;

            BandsDataGrid.ItemsSource = dbHelper.ExecuteQuery(
                "SELECT BandID, BandName, Genre, MembersCount, BandDiscount FROM dbo.MusicBand ORDER BY BandID").DefaultView;
        }

        private void ClientsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClientsDataGrid.SelectedItem is DataRowView row)
            {
                ClientFullNameTxt.Text = row["FullName"].ToString();
                ClientPhoneTxt.Text = row["Phone"].ToString();
                ClientSocialTxt.Text = row["SocialLink"] == DBNull.Value ? "" : row["SocialLink"].ToString();
                ClientDiscountTxt.Text = row["DiscountPercent"].ToString();
            }
        }

        private void AddClientBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ClientFullNameTxt.Text) || string.IsNullOrWhiteSpace(ClientPhoneTxt.Text))
            {
                MessageBox.Show("Заполните обязательные поля: ФИО и Телефон.");
                return;
            }
            if (!decimal.TryParse(ClientDiscountTxt.Text.Replace(".", ","), out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100%.");
                return;
            }

            string query = @"
                INSERT INTO dbo.Client (FullName, Phone, SocialLink, DiscountPercent)
                VALUES (@fullName, @phone, @social, @discount)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@fullName", ClientFullNameTxt.Text.Trim()),
                new SqlParameter("@phone", ClientPhoneTxt.Text.Trim()),
                new SqlParameter("@social", string.IsNullOrWhiteSpace(ClientSocialTxt.Text) ? (object)DBNull.Value : ClientSocialTxt.Text.Trim()),
                new SqlParameter("@discount", discount)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Клиент добавлен.");
                LoadClientsAndBandsBtn_Click(null, null);
            }
        }

        private void UpdateClientBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(ClientsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите клиента.");
                return;
            }
            if (!decimal.TryParse(ClientDiscountTxt.Text.Replace(".", ","), out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100%.");
                return;
            }

            int id = Convert.ToInt32(row["ClientID"]);
            string query = @"
                UPDATE dbo.Client
                SET FullName = @fullName, Phone = @phone, SocialLink = @social, DiscountPercent = @discount
                WHERE ClientID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@fullName", ClientFullNameTxt.Text.Trim()),
                new SqlParameter("@phone", ClientPhoneTxt.Text.Trim()),
                new SqlParameter("@social", string.IsNullOrWhiteSpace(ClientSocialTxt.Text) ? (object)DBNull.Value : ClientSocialTxt.Text.Trim()),
                new SqlParameter("@discount", discount),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Данные клиента обновлены.");
                LoadClientsAndBandsBtn_Click(null, null);
            }
        }

        private void DeleteClientBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(ClientsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите клиента.");
                return;
            }

            if (MessageBox.Show("Удалить выбранного клиента?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["ClientID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Client WHERE ClientID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Клиент удален.");
                    LoadClientsAndBandsBtn_Click(null, null);
                }
            }
        }

        private void BandsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BandsDataGrid.SelectedItem is DataRowView row)
            {
                BandNameTxt.Text = row["BandName"].ToString();
                BandGenreTxt.Text = row["Genre"] == DBNull.Value ? "" : row["Genre"].ToString();
                BandMembersTxt.Text = row["MembersCount"].ToString();
                BandDiscountTxt.Text = row["BandDiscount"].ToString();
            }
        }

        private void AddBandBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(BandNameTxt.Text))
            {
                MessageBox.Show("Введите название группы.");
                return;
            }
            if (!int.TryParse(BandMembersTxt.Text, out int members) || members < 1 ||
                !decimal.TryParse(BandDiscountTxt.Text.Replace(".", ","), out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Проверьте количество участников (>= 1) и скидку (0–100%).");
                return;
            }

            string query = @"
                INSERT INTO dbo.MusicBand (BandName, Genre, MembersCount, BandDiscount)
                VALUES (@name, @genre, @members, @discount)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", BandNameTxt.Text.Trim()),
                new SqlParameter("@genre", string.IsNullOrWhiteSpace(BandGenreTxt.Text) ? (object)DBNull.Value : BandGenreTxt.Text.Trim()),
                new SqlParameter("@members", members),
                new SqlParameter("@discount", discount)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Группа добавлена.");
                LoadClientsAndBandsBtn_Click(null, null);
            }
        }

        private void UpdateBandBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BandsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите группу.");
                return;
            }
            if (!int.TryParse(BandMembersTxt.Text, out int members) || members < 1 ||
                !decimal.TryParse(BandDiscountTxt.Text.Replace(".", ","), out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Проверьте количество участников (>= 1) и скидку (0–100%).");
                return;
            }

            int id = Convert.ToInt32(row["BandID"]);
            string query = @"
                UPDATE dbo.MusicBand
                SET BandName = @name, Genre = @genre, MembersCount = @members, BandDiscount = @discount
                WHERE BandID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", BandNameTxt.Text.Trim()),
                new SqlParameter("@genre", string.IsNullOrWhiteSpace(BandGenreTxt.Text) ? (object)DBNull.Value : BandGenreTxt.Text.Trim()),
                new SqlParameter("@members", members),
                new SqlParameter("@discount", discount),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Данные группы обновлены.");
                LoadClientsAndBandsBtn_Click(null, null);
            }
        }

        private void DeleteBandBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BandsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите группу.");
                return;
            }

            if (MessageBox.Show("Удалить выбранную группу?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["BandID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.MusicBand WHERE BandID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Группа удалена.");
                    LoadClientsAndBandsBtn_Click(null, null);
                }
            }
        }

        // 2. БРОНИРОВАНИЯ (Booking)

        private void LoadBookingsBtn_Click(object sender, RoutedEventArgs e)
        {
            string query = @"
                SELECT b.BookingID, b.ClientID, c.FullName AS ClientName,
                       b.BandID, mb.BandName,
                       b.RoomID, rm.RoomName,
                       b.TariffID, t.TariffName,
                       b.AdminID, s.FullName AS AdminName,
                       b.StartTime, b.EndTime, b.Status, b.TotalCost
                FROM dbo.Booking b
                INNER JOIN dbo.Client c ON b.ClientID = c.ClientID
                LEFT JOIN dbo.MusicBand mb ON b.BandID = mb.BandID
                INNER JOIN dbo.RehearsalRoom rm ON b.RoomID = rm.RoomID
                INNER JOIN dbo.Tariff t ON b.TariffID = t.TariffID
                INNER JOIN dbo.Staff s ON b.AdminID = s.StaffID
                ORDER BY b.BookingID DESC";

            BookingsDataGrid.ItemsSource = dbHelper.ExecuteQuery(query).DefaultView;

            BookClientCmb.ItemsSource = dbHelper.ExecuteQuery("SELECT ClientID, FullName FROM dbo.Client ORDER BY FullName").DefaultView;
            BookBandCmb.ItemsSource = dbHelper.ExecuteQuery("SELECT BandID, BandName FROM dbo.MusicBand ORDER BY BandName").DefaultView;
            BookRoomCmb.ItemsSource = dbHelper.ExecuteQuery("SELECT RoomID, RoomName FROM dbo.RehearsalRoom ORDER BY RoomID").DefaultView;
            BookTariffCmb.ItemsSource = dbHelper.ExecuteQuery("SELECT TariffID, TariffName FROM dbo.Tariff ORDER BY TariffID").DefaultView;
            BookAdminCmb.ItemsSource = dbHelper.ExecuteQuery("SELECT StaffID, FullName FROM dbo.Staff ORDER BY FullName").DefaultView;
        }

        private void ClearBookBandBtn_Click(object sender, RoutedEventArgs e)
        {
            BookBandCmb.SelectedIndex = -1;
        }

        private void BookingsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BookingsDataGrid.SelectedItem is DataRowView row)
            {
                BookClientCmb.SelectedValue = row["ClientID"];
                BookBandCmb.SelectedValue = row["BandID"] == DBNull.Value ? null : row["BandID"];
                BookRoomCmb.SelectedValue = row["RoomID"];
                BookTariffCmb.SelectedValue = row["TariffID"];
                BookAdminCmb.SelectedValue = row["AdminID"];
                BookStartTxt.Text = Convert.ToDateTime(row["StartTime"]).ToString("yyyy-MM-dd HH:mm:ss");
                BookEndTxt.Text = Convert.ToDateTime(row["EndTime"]).ToString("yyyy-MM-dd HH:mm:ss");
                BookStatusCmb.Text = row["Status"].ToString();
                BookTotalCostTxt.Text = row["TotalCost"].ToString();
            }
        }

        private void AddBookingBtn_Click(object sender, RoutedEventArgs e)
        {
            if (BookClientCmb.SelectedValue == null || BookRoomCmb.SelectedValue == null ||
                BookTariffCmb.SelectedValue == null || BookAdminCmb.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента, комнату, тариф и сотрудника.");
                return;
            }
            if (!DateTime.TryParse(BookStartTxt.Text, out DateTime startTime) ||
                !DateTime.TryParse(BookEndTxt.Text, out DateTime endTime) || endTime <= startTime ||
                !decimal.TryParse(BookTotalCostTxt.Text.Replace(".", ","), out decimal totalCost) || totalCost < 0)
            {
                MessageBox.Show("Проверьте даты (окончание > начала) и стоимость (>= 0).");
                return;
            }

            string query = @"
                INSERT INTO dbo.Booking (ClientID, BandID, RoomID, TariffID, AdminID, StartTime, EndTime, Status, TotalCost)
                VALUES (@clientId, @bandId, @roomId, @tariffId, @adminId, @start, @end, @status, @cost)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@clientId", BookClientCmb.SelectedValue),
                new SqlParameter("@bandId", BookBandCmb.SelectedValue ?? (object)DBNull.Value),
                new SqlParameter("@roomId", BookRoomCmb.SelectedValue),
                new SqlParameter("@tariffId", BookTariffCmb.SelectedValue),
                new SqlParameter("@adminId", BookAdminCmb.SelectedValue),
                new SqlParameter("@start", startTime),
                new SqlParameter("@end", endTime),
                new SqlParameter("@status", BookStatusCmb.Text),
                new SqlParameter("@cost", totalCost)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Бронирование добавлено.");
                LoadBookingsBtn_Click(null, null);
            }
        }

        private void UpdateBookingBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BookingsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите бронирование.");
                return;
            }
            if (!DateTime.TryParse(BookStartTxt.Text, out DateTime startTime) ||
                !DateTime.TryParse(BookEndTxt.Text, out DateTime endTime) || endTime <= startTime ||
                !decimal.TryParse(BookTotalCostTxt.Text.Replace(".", ","), out decimal totalCost) || totalCost < 0)
            {
                MessageBox.Show("Проверьте даты и стоимость.");
                return;
            }

            int id = Convert.ToInt32(row["BookingID"]);
            string query = @"
                UPDATE dbo.Booking
                SET ClientID = @clientId, BandID = @bandId, RoomID = @roomId, TariffID = @tariffId,
                    AdminID = @adminId, StartTime = @start, EndTime = @end, Status = @status, TotalCost = @cost
                WHERE BookingID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@clientId", BookClientCmb.SelectedValue),
                new SqlParameter("@bandId", BookBandCmb.SelectedValue ?? (object)DBNull.Value),
                new SqlParameter("@roomId", BookRoomCmb.SelectedValue),
                new SqlParameter("@tariffId", BookTariffCmb.SelectedValue),
                new SqlParameter("@adminId", BookAdminCmb.SelectedValue),
                new SqlParameter("@start", startTime),
                new SqlParameter("@end", endTime),
                new SqlParameter("@status", BookStatusCmb.Text),
                new SqlParameter("@cost", totalCost),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Бронирование обновлено.");
                LoadBookingsBtn_Click(null, null);
            }
        }

        private void DeleteBookingBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BookingsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите бронирование.");
                return;
            }

            if (MessageBox.Show("Удалить выбранное бронирование?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["BookingID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Booking WHERE BookingID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Бронирование удалено.");
                    LoadBookingsBtn_Click(null, null);
                }
            }
        }

        // 3. АРЕНДА ОБОРУДОВАНИЯ (BookingEquipment)

        private void LoadBookingEquipBtn_Click(object sender, RoutedEventArgs e)
        {
            string query = @"
                SELECT be.BookingEquipmentID, be.BookingID, be.EquipmentID,
                       e.ModelName AS EquipmentModel, e.SerialNumber,
                       be.Quantity, be.ConditionNote
                FROM dbo.BookingEquipment be
                INNER JOIN dbo.Equipment e ON be.EquipmentID = e.EquipmentID
                ORDER BY be.BookingEquipmentID DESC";

            BookingEquipDataGrid.ItemsSource = dbHelper.ExecuteQuery(query).DefaultView;
            BeBookingCmb.ItemsSource = GetBookingsLookup().DefaultView;
            BeEquipCmb.ItemsSource = dbHelper.ExecuteQuery(@"
                SELECT EquipmentID, ModelName + N' [' + SerialNumber + N']' AS DisplayInfo
                FROM dbo.Equipment ORDER BY EquipmentID").DefaultView;
        }

        private void BookingEquipDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BookingEquipDataGrid.SelectedItem is DataRowView row)
            {
                BeBookingCmb.SelectedValue = row["BookingID"];
                BeEquipCmb.SelectedValue = row["EquipmentID"];
                BeQtyTxt.Text = row["Quantity"].ToString();
                BeNoteTxt.Text = row["ConditionNote"] == DBNull.Value ? "" : row["ConditionNote"].ToString();
            }
        }

        private void AddBeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (BeBookingCmb.SelectedValue == null || BeEquipCmb.SelectedValue == null)
            {
                MessageBox.Show("Выберите бронирование и оборудование.");
                return;
            }
            if (!int.TryParse(BeQtyTxt.Text, out int qty) || qty < 1)
            {
                MessageBox.Show("Количество должно быть >= 1.");
                return;
            }

            string query = @"
                INSERT INTO dbo.BookingEquipment (BookingID, EquipmentID, Quantity, ConditionNote)
                VALUES (@bookingId, @equipId, @qty, @note)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", BeBookingCmb.SelectedValue),
                new SqlParameter("@equipId", BeEquipCmb.SelectedValue),
                new SqlParameter("@qty", qty),
                new SqlParameter("@note", string.IsNullOrWhiteSpace(BeNoteTxt.Text) ? (object)DBNull.Value : BeNoteTxt.Text.Trim())
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Запись аренды оборудования добавлена.");
                LoadBookingEquipBtn_Click(null, null);
            }
        }

        private void UpdateBeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BookingEquipDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите запись в таблице.");
                return;
            }
            if (BeBookingCmb.SelectedValue == null || BeEquipCmb.SelectedValue == null ||
                !int.TryParse(BeQtyTxt.Text, out int qty) || qty < 1)
            {
                MessageBox.Show("Проверьте выбранные значения и количество (>= 1).");
                return;
            }

            int id = Convert.ToInt32(row["BookingEquipmentID"]);
            string query = @"
                UPDATE dbo.BookingEquipment
                SET BookingID = @bookingId, EquipmentID = @equipId, Quantity = @qty, ConditionNote = @note
                WHERE BookingEquipmentID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", BeBookingCmb.SelectedValue),
                new SqlParameter("@equipId", BeEquipCmb.SelectedValue),
                new SqlParameter("@qty", qty),
                new SqlParameter("@note", string.IsNullOrWhiteSpace(BeNoteTxt.Text) ? (object)DBNull.Value : BeNoteTxt.Text.Trim()),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Запись аренды оборудования обновлена.");
                LoadBookingEquipBtn_Click(null, null);
            }
        }

        private void DeleteBeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(BookingEquipDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите запись для удаления.");
                return;
            }

            if (MessageBox.Show("Удалить выбранную запись аренды оборудования?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["BookingEquipmentID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.BookingEquipment WHERE BookingEquipmentID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Запись удалена.");
                    LoadBookingEquipBtn_Click(null, null);
                }
            }
        }

        // 4. ЗВУКОЗАПИСЬ (RecordingSession)

        private void LoadRecordingsBtn_Click(object sender, RoutedEventArgs e)
        {
            string query = @"
                SELECT rs.RecordingID, rs.BookingID, rs.EngineerID, s.FullName AS EngineerName,
                       rs.RecordingMode, rs.AudioFormat, rs.ChannelsCount,
                       rs.PostProcessing, rs.DeliveryLink, rs.SessionStatus, rs.RecordingCost
                FROM dbo.RecordingSession rs
                INNER JOIN dbo.Staff s ON rs.EngineerID = s.StaffID
                ORDER BY rs.RecordingID DESC";

            RecordingsDataGrid.ItemsSource = dbHelper.ExecuteQuery(query).DefaultView;
            RecBookingCmb.ItemsSource = GetBookingsLookup().DefaultView;
            RecEngineerCmb.ItemsSource = dbHelper.ExecuteQuery(
                "SELECT StaffID, FullName FROM dbo.Staff WHERE Position IN (N'Звукорежиссер', N'Старший звукорежиссер') ORDER BY FullName").DefaultView;
        }

        private void RecordingsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RecordingsDataGrid.SelectedItem is DataRowView row)
            {
                RecBookingCmb.SelectedValue = row["BookingID"];
                RecEngineerCmb.SelectedValue = row["EngineerID"];
                RecModeCmb.Text = row["RecordingMode"].ToString();
                RecFormatTxt.Text = row["AudioFormat"].ToString();
                RecChannelsTxt.Text = row["ChannelsCount"].ToString();
                RecPostProcCmb.Text = row["PostProcessing"].ToString();
                RecLinkTxt.Text = row["DeliveryLink"] == DBNull.Value ? "" : row["DeliveryLink"].ToString();
                RecStatusCmb.Text = row["SessionStatus"].ToString();
                RecCostTxt.Text = row["RecordingCost"].ToString();
            }
        }

        private void AddRecBtn_Click(object sender, RoutedEventArgs e)
        {
            if (RecBookingCmb.SelectedValue == null || RecEngineerCmb.SelectedValue == null)
            {
                MessageBox.Show("Выберите бронирование и звукорежиссера.");
                return;
            }
            if (!int.TryParse(RecChannelsTxt.Text, out int channels) || channels < 1 || channels > 64 ||
                !decimal.TryParse(RecCostTxt.Text.Replace(".", ","), out decimal cost) || cost < 0)
            {
                MessageBox.Show("Проверьте количество каналов (1–64) и стоимость (>= 0).");
                return;
            }

            string query = @"
                INSERT INTO dbo.RecordingSession
                (BookingID, EngineerID, RecordingMode, AudioFormat, ChannelsCount, PostProcessing, DeliveryLink, SessionStatus, RecordingCost)
                VALUES (@bookingId, @engId, @mode, @format, @channels, @post, @link, @status, @cost)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", RecBookingCmb.SelectedValue),
                new SqlParameter("@engId", RecEngineerCmb.SelectedValue),
                new SqlParameter("@mode", RecModeCmb.Text),
                new SqlParameter("@format", RecFormatTxt.Text.Trim()),
                new SqlParameter("@channels", channels),
                new SqlParameter("@post", RecPostProcCmb.Text),
                new SqlParameter("@link", string.IsNullOrWhiteSpace(RecLinkTxt.Text) ? (object)DBNull.Value : RecLinkTxt.Text.Trim()),
                new SqlParameter("@status", RecStatusCmb.Text),
                new SqlParameter("@cost", cost)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Сессия звукозаписи добавлена.");
                LoadRecordingsBtn_Click(null, null);
            }
        }

        private void UpdateRecBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(RecordingsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите сессию звукозаписи.");
                return;
            }
            if (!int.TryParse(RecChannelsTxt.Text, out int channels) || channels < 1 || channels > 64 ||
                !decimal.TryParse(RecCostTxt.Text.Replace(".", ","), out decimal cost) || cost < 0)
            {
                MessageBox.Show("Проверьте количество каналов (1–64) и стоимость (>= 0).");
                return;
            }

            int id = Convert.ToInt32(row["RecordingID"]);
            string query = @"
                UPDATE dbo.RecordingSession
                SET BookingID = @bookingId, EngineerID = @engId, RecordingMode = @mode, AudioFormat = @format,
                    ChannelsCount = @channels, PostProcessing = @post, DeliveryLink = @link,
                    SessionStatus = @status, RecordingCost = @cost
                WHERE RecordingID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", RecBookingCmb.SelectedValue),
                new SqlParameter("@engId", RecEngineerCmb.SelectedValue),
                new SqlParameter("@mode", RecModeCmb.Text),
                new SqlParameter("@format", RecFormatTxt.Text.Trim()),
                new SqlParameter("@channels", channels),
                new SqlParameter("@post", RecPostProcCmb.Text),
                new SqlParameter("@link", string.IsNullOrWhiteSpace(RecLinkTxt.Text) ? (object)DBNull.Value : RecLinkTxt.Text.Trim()),
                new SqlParameter("@status", RecStatusCmb.Text),
                new SqlParameter("@cost", cost),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Сессия звукозаписи обновлена.");
                LoadRecordingsBtn_Click(null, null);
            }
        }

        private void DeleteRecBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(RecordingsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите сессию звукозаписи.");
                return;
            }

            if (MessageBox.Show("Удалить выбранную сессию звукозаписи?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["RecordingID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.RecordingSession WHERE RecordingID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Сессия удалена.");
                    LoadRecordingsBtn_Click(null, null);
                }
            }
        }

        // 5. ПЛАТЕЖИ (Payment)

        private void LoadPaymentsBtn_Click(object sender, RoutedEventArgs e)
        {
            PaymentsDataGrid.ItemsSource = dbHelper.ExecuteQuery(
                "SELECT PaymentID, BookingID, PaymentDate, PaymentMethod, PaymentType, Amount FROM dbo.Payment ORDER BY PaymentID DESC").DefaultView;
            PayBookingCmb.ItemsSource = GetBookingsLookup().DefaultView;
        }

        private void PaymentsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PaymentsDataGrid.SelectedItem is DataRowView row)
            {
                PayBookingCmb.SelectedValue = row["BookingID"];
                PayDateTxt.Text = Convert.ToDateTime(row["PaymentDate"]).ToString("yyyy-MM-dd HH:mm:ss");
                PayMethodCmb.Text = row["PaymentMethod"].ToString();
                PayTypeCmb.Text = row["PaymentType"].ToString();
                PayAmountTxt.Text = row["Amount"].ToString();
            }
        }

        private void AddPaymentBtn_Click(object sender, RoutedEventArgs e)
        {
            if (PayBookingCmb.SelectedValue == null)
            {
                MessageBox.Show("Выберите бронирование.");
                return;
            }
            if (!decimal.TryParse(PayAmountTxt.Text.Replace(".", ","), out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Сумма платежа должна быть > 0.");
                return;
            }

            DateTime payDate = DateTime.TryParse(PayDateTxt.Text, out DateTime d) ? d : DateTime.Now;

            string query = @"
                INSERT INTO dbo.Payment (BookingID, PaymentDate, PaymentMethod, PaymentType, Amount)
                VALUES (@bookingId, @date, @method, @type, @amount)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", PayBookingCmb.SelectedValue),
                new SqlParameter("@date", payDate),
                new SqlParameter("@method", PayMethodCmb.Text),
                new SqlParameter("@type", PayTypeCmb.Text),
                new SqlParameter("@amount", amount)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Платеж добавлен.");
                LoadPaymentsBtn_Click(null, null);
            }
        }

        private void UpdatePaymentBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(PaymentsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите платеж.");
                return;
            }
            if (PayBookingCmb.SelectedValue == null ||
                !DateTime.TryParse(PayDateTxt.Text, out DateTime payDate) ||
                !decimal.TryParse(PayAmountTxt.Text.Replace(".", ","), out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Проверьте бронирование, дату и сумму (> 0).");
                return;
            }

            int id = Convert.ToInt32(row["PaymentID"]);
            string query = @"
                UPDATE dbo.Payment
                SET BookingID = @bookingId, PaymentDate = @date, PaymentMethod = @method, PaymentType = @type, Amount = @amount
                WHERE PaymentID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@bookingId", PayBookingCmb.SelectedValue),
                new SqlParameter("@date", payDate),
                new SqlParameter("@method", PayMethodCmb.Text),
                new SqlParameter("@type", PayTypeCmb.Text),
                new SqlParameter("@amount", amount),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Платеж обновлен.");
                LoadPaymentsBtn_Click(null, null);
            }
        }

        private void DeletePaymentBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(PaymentsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите платеж.");
                return;
            }

            if (MessageBox.Show("Удалить выбранный платеж?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["PaymentID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Payment WHERE PaymentID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Платеж удален.");
                    LoadPaymentsBtn_Click(null, null);
                }
            }
        }

        // 6. СПРАВОЧНИКИ (RehearsalRoom, Tariff, Equipment)

        private void LoadAllRefsBtn_Click(object sender, RoutedEventArgs e)
        {
            RoomsDataGrid.ItemsSource = dbHelper.ExecuteQuery("SELECT * FROM dbo.RehearsalRoom ORDER BY RoomID").DefaultView;
            TariffsDataGrid.ItemsSource = dbHelper.ExecuteQuery("SELECT * FROM dbo.Tariff ORDER BY TariffID").DefaultView;
            EquipDataGrid.ItemsSource = dbHelper.ExecuteQuery("SELECT * FROM dbo.Equipment ORDER BY EquipmentID").DefaultView;
        }

        private void RoomsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RoomsDataGrid.SelectedItem is DataRowView row)
            {
                RoomNameTxt.Text = row["RoomName"].ToString();
                RoomTypeCmb.Text = row["RoomType"].ToString();
                RoomAreaTxt.Text = row["AreaSqM"].ToString();
                RoomCapTxt.Text = row["MaxCapacity"].ToString();
                RoomBaseEquipTxt.Text = row["BaseEquipment"].ToString();
                RoomAvailCmb.Text = row["IsAvailable"].ToString();
            }
        }

        private void AddRoomBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(RoomNameTxt.Text) || string.IsNullOrWhiteSpace(RoomBaseEquipTxt.Text) ||
                !decimal.TryParse(RoomAreaTxt.Text.Replace(".", ","), out decimal area) || area <= 0 ||
                !int.TryParse(RoomCapTxt.Text, out int cap) || cap < 1)
            {
                MessageBox.Show("Проверьте поля комнаты.");
                return;
            }

            string query = @"
                INSERT INTO dbo.RehearsalRoom (RoomName, RoomType, AreaSqM, MaxCapacity, BaseEquipment, IsAvailable)
                VALUES (@name, @type, @area, @cap, @equip, @avail)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", RoomNameTxt.Text.Trim()),
                new SqlParameter("@type", RoomTypeCmb.Text),
                new SqlParameter("@area", area),
                new SqlParameter("@cap", cap),
                new SqlParameter("@equip", RoomBaseEquipTxt.Text.Trim()),
                new SqlParameter("@avail", RoomAvailCmb.Text)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Комната добавлена.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void UpdateRoomBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(RoomsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите комнату.");
                return;
            }
            if (!decimal.TryParse(RoomAreaTxt.Text.Replace(".", ","), out decimal area) || area <= 0 ||
                !int.TryParse(RoomCapTxt.Text, out int cap) || cap < 1)
            {
                MessageBox.Show("Проверьте площадь (> 0) и вместимость (>= 1).");
                return;
            }

            int id = Convert.ToInt32(row["RoomID"]);
            string query = @"
                UPDATE dbo.RehearsalRoom
                SET RoomName = @name, RoomType = @type, AreaSqM = @area, MaxCapacity = @cap,
                    BaseEquipment = @equip, IsAvailable = @avail
                WHERE RoomID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", RoomNameTxt.Text.Trim()),
                new SqlParameter("@type", RoomTypeCmb.Text),
                new SqlParameter("@area", area),
                new SqlParameter("@cap", cap),
                new SqlParameter("@equip", RoomBaseEquipTxt.Text.Trim()),
                new SqlParameter("@avail", RoomAvailCmb.Text),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Комната обновлена.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void DeleteRoomBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(RoomsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите комнату.");
                return;
            }

            if (MessageBox.Show("Удалить выбранную комнату?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["RoomID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.RehearsalRoom WHERE RoomID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Комната удалена.");
                    LoadAllRefsBtn_Click(null, null);
                }
            }
        }

        private void TariffsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TariffsDataGrid.SelectedItem is DataRowView row)
            {
                TariffNameTxt.Text = row["TariffName"].ToString();
                TariffCatCmb.Text = row["ServiceCategory"].ToString();
                TariffRateTxt.Text = row["HourlyRate"].ToString();
                TariffIntervalTxt.Text = row["TimeInterval"].ToString();
                TariffMinHoursTxt.Text = row["MinHours"].ToString();
            }
        }

        private void AddTariffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TariffNameTxt.Text) || string.IsNullOrWhiteSpace(TariffIntervalTxt.Text) ||
                !decimal.TryParse(TariffRateTxt.Text.Replace(".", ","), out decimal rate) || rate <= 0 ||
                !int.TryParse(TariffMinHoursTxt.Text, out int minHours) || minHours < 1)
            {
                MessageBox.Show("Проверьте поля тарифа.");
                return;
            }

            string query = @"
                INSERT INTO dbo.Tariff (TariffName, ServiceCategory, HourlyRate, TimeInterval, MinHours)
                VALUES (@name, @cat, @rate, @interval, @minHours)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", TariffNameTxt.Text.Trim()),
                new SqlParameter("@cat", TariffCatCmb.Text),
                new SqlParameter("@rate", rate),
                new SqlParameter("@interval", TariffIntervalTxt.Text.Trim()),
                new SqlParameter("@minHours", minHours)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Тариф добавлен.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void UpdateTariffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(TariffsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите тариф.");
                return;
            }
            if (!decimal.TryParse(TariffRateTxt.Text.Replace(".", ","), out decimal rate) || rate <= 0 ||
                !int.TryParse(TariffMinHoursTxt.Text, out int minHours) || minHours < 1)
            {
                MessageBox.Show("Проверьте ставку (> 0) и мин. часов (>= 1).");
                return;
            }

            int id = Convert.ToInt32(row["TariffID"]);
            string query = @"
                UPDATE dbo.Tariff
                SET TariffName = @name, ServiceCategory = @cat, HourlyRate = @rate,
                    TimeInterval = @interval, MinHours = @minHours
                WHERE TariffID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@name", TariffNameTxt.Text.Trim()),
                new SqlParameter("@cat", TariffCatCmb.Text),
                new SqlParameter("@rate", rate),
                new SqlParameter("@interval", TariffIntervalTxt.Text.Trim()),
                new SqlParameter("@minHours", minHours),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Тариф обновлен.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void DeleteTariffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(TariffsDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите тариф.");
                return;
            }

            if (MessageBox.Show("Удалить выбранный тариф?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["TariffID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Tariff WHERE TariffID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Тариф удален.");
                    LoadAllRefsBtn_Click(null, null);
                }
            }
        }

        private void EquipDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (EquipDataGrid.SelectedItem is DataRowView row)
            {
                EqCategoryTxt.Text = row["Category"].ToString();
                EqModelTxt.Text = row["ModelName"].ToString();
                EqSerialTxt.Text = row["SerialNumber"].ToString();
                EqPriceTxt.Text = row["RentalPricePerHour"].ToString();
                EqStatusCmb.Text = row["TechnicalStatus"].ToString();
            }
        }

        private void AddEqBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EqCategoryTxt.Text) || string.IsNullOrWhiteSpace(EqModelTxt.Text) ||
                string.IsNullOrWhiteSpace(EqSerialTxt.Text) ||
                !decimal.TryParse(EqPriceTxt.Text.Replace(".", ","), out decimal price) || price < 0)
            {
                MessageBox.Show("Проверьте поля оборудования.");
                return;
            }

            string query = @"
                INSERT INTO dbo.Equipment (Category, ModelName, SerialNumber, RentalPricePerHour, TechnicalStatus)
                VALUES (@cat, @model, @serial, @price, @status)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@cat", EqCategoryTxt.Text.Trim()),
                new SqlParameter("@model", EqModelTxt.Text.Trim()),
                new SqlParameter("@serial", EqSerialTxt.Text.Trim()),
                new SqlParameter("@price", price),
                new SqlParameter("@status", EqStatusCmb.Text)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Оборудование добавлено.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void UpdateEqBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(EquipDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите оборудование.");
                return;
            }
            if (!decimal.TryParse(EqPriceTxt.Text.Replace(".", ","), out decimal price) || price < 0)
            {
                MessageBox.Show("Цена проката должна быть >= 0.");
                return;
            }

            int id = Convert.ToInt32(row["EquipmentID"]);
            string query = @"
                UPDATE dbo.Equipment
                SET Category = @cat, ModelName = @model, SerialNumber = @serial,
                    RentalPricePerHour = @price, TechnicalStatus = @status
                WHERE EquipmentID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@cat", EqCategoryTxt.Text.Trim()),
                new SqlParameter("@model", EqModelTxt.Text.Trim()),
                new SqlParameter("@serial", EqSerialTxt.Text.Trim()),
                new SqlParameter("@price", price),
                new SqlParameter("@status", EqStatusCmb.Text),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Данные оборудования обновлены.");
                LoadAllRefsBtn_Click(null, null);
            }
        }

        private void DeleteEqBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(EquipDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите оборудование.");
                return;
            }

            if (MessageBox.Show("Удалить выбранное оборудование?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["EquipmentID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Equipment WHERE EquipmentID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Оборудование удалено.");
                    LoadAllRefsBtn_Click(null, null);
                }
            }
        }

        // 7. СОТРУДНИКИ (Staff)

        private void LoadStaffBtn_Click(object sender, RoutedEventArgs e)
        {
            StaffDataGrid.ItemsSource = dbHelper.ExecuteQuery(
                "SELECT StaffID, FullName, Phone, Position, Specialization FROM dbo.Staff ORDER BY StaffID").DefaultView;
        }

        private void StaffDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StaffDataGrid.SelectedItem is DataRowView row)
            {
                StaffFullNameTxt.Text = row["FullName"].ToString();
                StaffPhoneTxt.Text = row["Phone"].ToString();
                StaffPositionCmb.Text = row["Position"].ToString();
                StaffSpecTxt.Text = row["Specialization"] == DBNull.Value ? "" : row["Specialization"].ToString();
            }
        }

        private void AddStaffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(StaffFullNameTxt.Text) || string.IsNullOrWhiteSpace(StaffPhoneTxt.Text))
            {
                MessageBox.Show("Заполните ФИО и Телефон сотрудника.");
                return;
            }

            string query = @"
                INSERT INTO dbo.Staff (FullName, Phone, Position, Specialization)
                VALUES (@fullName, @phone, @position, @spec)";

            SqlParameter[] parameters =
            {
                new SqlParameter("@fullName", StaffFullNameTxt.Text.Trim()),
                new SqlParameter("@phone", StaffPhoneTxt.Text.Trim()),
                new SqlParameter("@position", StaffPositionCmb.Text),
                new SqlParameter("@spec", string.IsNullOrWhiteSpace(StaffSpecTxt.Text) ? (object)DBNull.Value : StaffSpecTxt.Text.Trim())
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Сотрудник добавлен.");
                LoadStaffBtn_Click(null, null);
            }
        }

        private void UpdateStaffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(StaffDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите сотрудника.");
                return;
            }

            int id = Convert.ToInt32(row["StaffID"]);
            string query = @"
                UPDATE dbo.Staff
                SET FullName = @fullName, Phone = @phone, Position = @position, Specialization = @spec
                WHERE StaffID = @id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@fullName", StaffFullNameTxt.Text.Trim()),
                new SqlParameter("@phone", StaffPhoneTxt.Text.Trim()),
                new SqlParameter("@position", StaffPositionCmb.Text),
                new SqlParameter("@spec", string.IsNullOrWhiteSpace(StaffSpecTxt.Text) ? (object)DBNull.Value : StaffSpecTxt.Text.Trim()),
                new SqlParameter("@id", id)
            };

            if (dbHelper.ExecuteNonQuery(query, parameters) > 0)
            {
                MessageBox.Show("Данные сотрудника обновлены.");
                LoadStaffBtn_Click(null, null);
            }
        }

        private void DeleteStaffBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(StaffDataGrid.SelectedItem is DataRowView row))
            {
                MessageBox.Show("Выберите сотрудника.");
                return;
            }

            if (MessageBox.Show("Удалить выбранного сотрудника?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                int id = Convert.ToInt32(row["StaffID"]);
                if (dbHelper.ExecuteNonQuery("DELETE FROM dbo.Staff WHERE StaffID = @id", new[] { new SqlParameter("@id", id) }) > 0)
                {
                    MessageBox.Show("Сотрудник удален.");
                    LoadStaffBtn_Click(null, null);
                }
            }
        }
    }
}