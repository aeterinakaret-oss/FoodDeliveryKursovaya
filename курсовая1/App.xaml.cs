using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;

namespace курсовая1
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Настройка русской локализации
            var ru = new CultureInfo("ru-RU");
            Thread.CurrentThread.CurrentCulture = ru;
            Thread.CurrentThread.CurrentUICulture = ru;
            CultureInfo.DefaultThreadCurrentCulture = ru;
            CultureInfo.DefaultThreadCurrentUICulture = ru;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(
                    XmlLanguage.GetLanguage(ru.IetfLanguageTag)));

            // Включаем инициализацию БД (на всякий случай, если она не сработает в статическом конструкторе)
            try
            {
                Database.Initialize();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Ошибка инициализации базы данных:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Запрещаем программе закрываться, пока мы сами ей не скажем
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }
    }
}

