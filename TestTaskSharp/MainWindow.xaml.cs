using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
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

namespace TestTaskSharp
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private string dbPath = "Test.db";
        public MainWindow()
        {
            InitializeComponent();

            if (!File.Exists(dbPath))
            {
                 var conn = new SqliteConnection($"Data Source={dbPath}");
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                CREATE TABLE Readings(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Year INT, Month INT,
                    HwsPrev REAL, HwsCurr REAL,
                    GwsPrev REAL, GwsCurr REAL,
                    DayPrev REAL, DayCurr REAL,
                    NightPrev REAL, NightCurr REAL,
                    Residents INT
                );";
                cmd.ExecuteNonQuery();
            }
        }

        public class ResultRow
        {
            public string Name { get; set; }
            public decimal Volume { get; set; }
            public string Unit { get; set; }
            public decimal Tariff { get; set; }
            public decimal Amount { get; set; }

            public ResultRow(string name, decimal vol, string unit, decimal tariff, decimal amount)
            {
                Name = name; Volume = vol; Unit = unit; Tariff = tariff; Amount = amount;
            }
        }
        private List<ResultRow> Calculate(int residents, decimal hwsPrev, decimal hwsCurr, decimal gwsPrev, decimal gwsCurr,
                                         decimal dayPrev, decimal dayCurr, decimal nightPrev, decimal nightCurr)
        {
            // тарифы и нормативы
            decimal tHws = 35.78m, nHws = 4.85m;
            decimal tGwsTn = 35.78m, nGwsTn = 4.01m;
            decimal tGwsTe = 998.69m, nGwsTe = 0.05349m;
            decimal tEeDay = 4.9m, tEeNight = 2.31m;
            decimal tEeNorm = 4.28m, nEe = 164m;

            var rows = new List<ResultRow>();

            // ХВС
            decimal vHws = (hwsCurr > 0) ? hwsCurr - hwsPrev : residents * nHws;
            rows.Add(new ResultRow("ХВС", vHws, "м³", tHws, vHws * tHws));

            // ГВС
            decimal vGwsTn = (gwsCurr > 0) ? gwsCurr - gwsPrev : residents * nGwsTn;
            decimal vGwsTe = vGwsTn * nGwsTe;
            rows.Add(new ResultRow("ГВС Теплоноситель", vGwsTn, "м³", tGwsTn, vGwsTn * tGwsTn));
            rows.Add(new ResultRow("ГВС Тепловая энергия", vGwsTe, "Гкал", tGwsTe, vGwsTe * tGwsTe));

            // ЭЭ
            if (dayCurr > 0 || nightCurr > 0) 
            {
                decimal vDay = dayCurr - dayPrev;
                decimal vNight = nightCurr - nightPrev;
                rows.Add(new ResultRow("ЭЭ день", vDay, "кВт·ч", tEeDay, vDay * tEeDay));
                rows.Add(new ResultRow("ЭЭ ночь", vNight, "кВт·ч", tEeNight, vNight * tEeNight));
            }
            else
            {
                decimal v = residents * nEe;
                rows.Add(new ResultRow("ЭЭ норматив", v, "кВт·ч", tEeNorm, v * tEeNorm));
            }

            return rows;
        }

        private decimal Parse(string s) => string.IsNullOrWhiteSpace(s) ? 0 : decimal.Parse(s);
    
        private void BtnCalculate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int year = int.Parse(txtYear.Text);
                int month = int.Parse(txtMonth.Text);
                int residents = int.Parse(txtResidents.Text);

                decimal hwsPrev = Parse(txtHwsPrev.Text);
                decimal hwsCurr = Parse(txtHwsCurr.Text);
                decimal gwsPrev = Parse(txtGwsPrev.Text);
                decimal gwsCurr = Parse(txtGwsCurr.Text);
                decimal dayPrev = Parse(txtDayPrev.Text);
                decimal dayCurr = Parse(txtDayCurr.Text);
                decimal nightPrev = Parse(txtNightPrev.Text);
                decimal nightCurr = Parse(txtNightCurr.Text);

                var results = Calculate(residents, hwsPrev, hwsCurr, gwsPrev, gwsCurr, dayPrev, dayCurr, nightPrev, nightCurr);

                dgResults.ItemsSource = results;
                txtTotal.Text = results.Sum(r => r.Amount).ToString("F2") + " руб.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int year = int.Parse(txtYear.Text);
                int month = int.Parse(txtMonth.Text);

                var conn = new SqliteConnection($"Data Source={dbPath}");
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                               INSERT INTO Readings(Year,Month,HwsPrev,HwsCurr,GwsPrev,GwsCurr,DayPrev,DayCurr,NightPrev,NightCurr,Residents)
                               VALUES($y,$m,$hp,$hc,$gp,$gc,$dp,$dc,$np,$nc,$res)";
                cmd.Parameters.AddWithValue("$y", year);
                cmd.Parameters.AddWithValue("$m", month);
                cmd.Parameters.AddWithValue("$hp", Parse(txtHwsPrev.Text));
                cmd.Parameters.AddWithValue("$hc", Parse(txtHwsCurr.Text));
                cmd.Parameters.AddWithValue("$gp", Parse(txtGwsPrev.Text));
                cmd.Parameters.AddWithValue("$gc", Parse(txtGwsCurr.Text));
                cmd.Parameters.AddWithValue("$dp", Parse(txtDayPrev.Text));
                cmd.Parameters.AddWithValue("$dc", Parse(txtDayCurr.Text));
                cmd.Parameters.AddWithValue("$np", Parse(txtNightPrev.Text));
                cmd.Parameters.AddWithValue("$nc", Parse(txtNightCurr.Text));
                cmd.Parameters.AddWithValue("$res", int.Parse(txtResidents.Text));
                cmd.ExecuteNonQuery();

                var result = MessageBox.Show(
                    $"Данные за {month}.{year} сохранены. Перейти к следующему месяцу?",
                    "Сохранено", MessageBoxButton.YesNo);

                if (result == MessageBoxResult.Yes)
                {
                    // авто-переход к следующему месяцу
                    if (month == 12) { month = 1; year++; }
                    else { month++; }

                    txtYear.Text = year.ToString();
                    txtMonth.Text = month.ToString();

                    // переносим «тек.» -> «пред.» и очищаем «тек.»
                    txtHwsPrev.Text = txtHwsCurr.Text; txtHwsCurr.Text = "";
                    txtGwsPrev.Text = txtGwsCurr.Text; txtGwsCurr.Text = "";
                    txtDayPrev.Text = txtDayCurr.Text; txtDayCurr.Text = "";
                    txtNightPrev.Text = txtNightCurr.Text; txtNightCurr.Text = "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }

        }
    }
}
