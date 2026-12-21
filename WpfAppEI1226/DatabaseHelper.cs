using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace WpfAppEI1226
{
    public class DatabaseHelper
    {
        public static string ConnectionString { get; set; }

        public DataTable ExecuteQuery(string query, SqlParameter[] parameters = null)
        {
            DataTable dataTable = new DataTable();

            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                    {
                        try
                        {
                            connection.Open();
                            adapter.Fill(dataTable);
                        }
                        catch (SqlException ex)
                        {
                            if (ex.Number == 229 || ex.Number == 230)
                            {
                                MessageBox.Show("У вашей роли нет прав на просмотр этих данных.", "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                            }
                            else
                            {
                                MessageBox.Show("Ошибка при выполнении запроса:\n" + ex.Message, "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Ошибка при выполнении запроса:\n" + ex.Message, "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            return dataTable;
        }

        public int ExecuteNonQuery(string query, SqlParameter[] parameters = null)
        {
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }

                    try
                    {
                        connection.Open();
                        return command.ExecuteNonQuery();
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 229 || ex.Number == 230)
                        {
                            MessageBox.Show("У вашей учетной записи нет прав на выполнение этой операции.", "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            MessageBox.Show("Нарушение уникальности данных (такой телефон, название, серийный номер или пара уже существуют).\n" + ex.Message, "Дубликат записи", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else if (ex.Number == 547)
                        {
                            MessageBox.Show("Нарушение ограничений целостности или внешних ключей.\n" + ex.Message, "Ошибка целостности", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else
                        {
                            MessageBox.Show("Ошибка при изменении данных:\n" + ex.Message, "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        return 0;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Произошла ошибка:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return 0;
                    }
                }
            }
        }
    }
}