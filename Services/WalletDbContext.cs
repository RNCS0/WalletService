using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace WalletService.Services
{
    public class WalletDbContext
    {
        public string ConnectionString { get; set; }

        public WalletDbContext(string connStr)
        {
            this.ConnectionString = connStr;
        }

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }

        // Generic Get Data Method
        public (bool isSuccess, string message, DataTable? data) GetData(string query)
        {
            DataTable dt = new DataTable();
            try
            {
                using (MySqlConnection conn = GetConnection())
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    MySqlDataReader reader = cmd.ExecuteReader();

                    if (reader.HasRows)
                    {
                        dt.Load(reader);
                    }
                    reader.Close();
                    conn.Close();
                }
                return (true, "Success", dt);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        // Generic Insert/Update Method
        public (bool isSuccess, string message, int id) ExecuteNonQuery(string query, bool isInsert = false)
        {
            try
            {
                using (MySqlConnection conn = GetConnection())
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    int lastId = isInsert ? (int)cmd.LastInsertedId : -1;
                    conn.Close();

                    return (true, rowsAffected > 0 ? "Success" : "No rows affected", lastId);
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message, -1);
            }
        }

        public string GetSettingsValue(string settingKey)
        {
            string query = "SELECT SETTING_VALUE FROM SETTINGS WHERE SETTING_KEY = '" + settingKey + "'";
            var result = GetData(query);
            if (result.isSuccess && result.data != null && result.data.Rows.Count > 0)
            {
                return result.data.Rows[0][0]?.ToString() ?? "";
            }
            return "";
        }
    }
}
