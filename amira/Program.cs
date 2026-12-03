using System;
using System.Windows.Forms;
using AmiraFitness.Data;
using AmiraFitness.Services;
using AmiraFitness.UI;

namespace AmiraFitness
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            IDataStore store = new JsonDataStore(JsonDataStore.DefaultPath());
            LoadResult loaded = store.Load();
            IClock clock = new SystemClock();

            var services = new AppServices(loaded.Data, store, clock);
            Application.Run(new MainForm(services, loaded.Notice));
        }
    }
}
