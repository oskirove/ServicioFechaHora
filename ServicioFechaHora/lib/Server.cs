using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ServicioFechaHora.lib
{
    internal class Server
    {
        private Socket MainSocket;
        public bool ServerRunning { set; get; } = true;
        public int Port { get; set; }

        public void InitServer()
        {
            bool trigger = false;
            IPEndPoint ie = null;

            using (MainSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                while (!trigger && Port < 65535)
                {
                    try
                    {
                        ie = new IPEndPoint(IPAddress.Any, Port);
                        MainSocket.Bind(ie);
                        trigger = true;
                    }
                    catch (SocketException ex)
                    {
                        if (ex.ErrorCode == 10048)
                        {
                            Console.WriteLine($"Puerto {Port} ocupado, probando el siguiente...");
                            Port++;
                        }
                    }
                }

                MainSocket.Listen(10);
                Console.WriteLine($"Servidor iniciado. " +
                $"Escuchando en {ie.Address}:{ie.Port}");
                Console.WriteLine("Esperando conexiones... (Ctrl+C para salir)");

                while (ServerRunning)
                {
                    try
                    {
                        Socket client = MainSocket.Accept();
                        Thread hilo = new Thread(() => ClientDispatcher(client));

                        hilo.Start();
                    }
                    catch (SocketException e)
                    {
                        ServerRunning = false;
                    }
                }
            }
        }

        private void ClientDispatcher(Socket sClient)
        {
            try
            {
                using (sClient)
                {
                    IPEndPoint ieClient = (IPEndPoint)sClient.RemoteEndPoint;
                    Console.WriteLine($"Cliente conectado:{ieClient.Address} " + $"en puerto {ieClient.Port}");
                    Encoding codificacion = Console.OutputEncoding;

                    using (NetworkStream ns = new NetworkStream(sClient))
                    using (StreamReader sr = new StreamReader(ns, codificacion))
                    using (StreamWriter sw = new StreamWriter(ns, codificacion))
                    {
                        sw.AutoFlush = true;
                        string[] msg = null;

                        string line = sr.ReadLine();

                        if (line == null)
                        {
                            Console.WriteLine("Cliente desconectado");
                            return;
                        }

                        line = line.Trim();

                        msg = line.Split(' ');

                        if (msg.Length == 1)
                        {
                            switch (msg[0].ToLower())
                            {
                                case "time":
                                    sw.WriteLine($"Hora: {DateTime.Now.ToString("HH:mm:ss")}");
                                    break;

                                case "date":
                                    sw.WriteLine($"Fecha: {DateTime.Now.ToString("dd/MM/yyyy")}");
                                    break;

                                case "all":
                                    sw.WriteLine($"Fecha y hora: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")}");
                                    break;
                                case "close":
                                    sw.WriteLine("El comando close está deshabilitado en modo servicio.");
                                    LogEvent("Intento de comando close: " + line);
                                    break;
                                default:
                                    sw.WriteLine("Comando no reconocido");
                                    LogEvent("Comando no válido: " + msg[0]);
                                    break;

                            }
                        }
                    }
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine($"El cliente cerró la conexión: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inesperado: {ex.Message}");
            }

        }

        public void LoadPortFromConfig()
        {
            string programData = Environment.GetEnvironmentVariable("PROGRAMDATA");
            string path = Path.Combine(programData, "config.txt");

            try
            {
                if (File.Exists(path))
                {
                    string contenido = File.ReadAllText(path).Trim();
                    Port = int.Parse(contenido);
                }
                else
                {
                    Port = 4321;
                }
            }
            catch (Exception ex)
            {
                LogEvent("Error al leer archivo de configuración: " + ex.Message);
                Port = 4321;
            }

            LogEvent("Puerto de escucha: " + Port);
        }

        private void LogEvent(string mensaje)
        {
            string source = "ServicioFechaHora";

            if (!EventLog.SourceExists(source))
                EventLog.CreateEventSource(source, "Application");

            EventLog.WriteEntry(source, mensaje, EventLogEntryType.Information);
        }

        private void LogCommand(string ip, int port, string comando)
        {
            string programData = Environment.GetEnvironmentVariable("PROGRAMDATA");
            string path = Path.Combine(programData, "log_servicio.txt");

            string linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {ip}:{port} | {comando}";
            File.AppendAllLines(path, new[] { linea });
        }

        public void StopServer()
        {
            try
            {
                ServerRunning = false;
                MainSocket?.Close();
            }
            catch (Exception e)
            {
                
            }
        }
    }
}

