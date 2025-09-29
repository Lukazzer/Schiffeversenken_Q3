using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Forms;


namespace SchiffeversenkenRaspberryProjekt
{
    class ConnectionThread
    {
        public TcpListener threadListener;
        private static List<StreamWriter> allSWs = new List<StreamWriter>();
        public static int connections = 0;
        
        //Thread, der immer prüft, ob sich ein neuer Client verbindet oder die Verbindung abbricht

        public void HandleConnection()
        {            
                TcpClient client = threadListener.AcceptTcpClient();

            if (connections == 2)
            {
                client.Client.Close();
                MessageBox.Show("Mehr als 2 Verbindugen sind nicht zugelassen!");
                
                return;
            }
                       
                NetworkStream ns = client.GetStream();
                StreamWriter sw = new StreamWriter(ns);
                StreamReader sr = new StreamReader(ns);
                
                allSWs.Add(sw);
                connections++;

                MessageBox.Show("Neuer Spieler verbunden (" + connections + " aktive Verbindung/en)");


                while (true)
                {
                    try
                    {
                        string data = sr.ReadLine();
                        
                        foreach (StreamWriter s in allSWs)
                        {
                            if (s == sw)
                            {
                                
                                //MessageBox.Show(data);
                            }
                            else
                            {
                                s.WriteLine(data);
                                s.Flush();
                            }
                        }

                        if (sr.EndOfStream)
                            break;
                    }
                    catch { }
                }

                allSWs.Remove(sw);
                ns.Close();
                client.Close();
                connections--;

                MessageBox.Show("Spieler hat Verbindung verloren (" + connections + " Aktive Verbindung/en)");
                            

        }
    }
}



