using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace SchiffeversenkenRaspberryProjekt
{
    class ThreadedServer
    {
       //Server wird in einem eigenen Thread gestartet
        private TcpListener server;

        public bool fehler = false;


        public ThreadedServer()
        {

            try
            {
                server = new TcpListener(GetLocalIPAddress(), 247);

                server.Start();


                while (true)
                {


                    while (!server.Pending())
                    {
                        Thread.Sleep(1000);
                    }

                    ConnectionThread newConnection = new ConnectionThread();
                    newConnection.threadListener = this.server;
                    Thread newThread = new Thread(new ThreadStart(newConnection.HandleConnection));
                    newThread.Start();

                }
            }
            catch
            {
                
               
                fehler = true;
                MessageBox.Show("Diese IP-Adresse wird schon von einem Server genutzt");
                
            }


        }

        //IP4-Adresse wird ausgelesen
        public static IPAddress GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip;
                }
            }
            throw new Exception("No network adapters with an IPv4 address in the system!");
        }
    }

}
