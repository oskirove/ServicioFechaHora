using ServicioFechaHora.lib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ServicioFechaHora
{
    public partial class ServicioFechaHora : ServiceBase
    {
        private Thread serverThread;
        private Server servidor;

        public ServicioFechaHora()
        {
            InitializeComponent();
            this.CanPauseAndContinue = false;
            this.CanStop = true;
            this.AutoLog = false;
        }

        protected override void OnStart(string[] args)
        {
            servidor = new Server();
            servidor.LoadPortFromConfig();

            serverThread = new Thread(servidor.InitServer);
            serverThread.Start();

        }

        protected override void OnStop()
        {
            servidor.ServerRunning = false;
            servidor.StopServer();
        }
    }
}
