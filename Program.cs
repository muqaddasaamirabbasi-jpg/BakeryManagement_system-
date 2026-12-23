using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    internal static class Program
    {
        static readonly HashSet<Form> done = new HashSet<Form>();

        [STAThread]
        static void Main()
        {
            System.IO.Directory.SetCurrentDirectory(Application.StartupPath);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Idle += ApplyTheme;   // style every screen when it opens
            Application.Run(new LoginForm());
        }

        static void ApplyTheme(object sender, EventArgs e)
        {
            foreach (Form form in Application.OpenForms.Cast<Form>().ToList())
                if (done.Add(form)) Theme.Apply(form);
        }
    }
}