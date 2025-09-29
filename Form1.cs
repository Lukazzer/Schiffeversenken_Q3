using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Sockets;
using System.Net;
using System.IO;
using System.Threading;
using Renci.SshNet;

namespace SchiffeversenkenRaspberryProjekt
{
    public partial class Schiffeversenken : Form
    {

        #region Variablen 
        string ip = "";
        private volatile bool connected = false;
        private Socket sock;
        private NetworkStream ns;
        private StreamReader sr;                  
        private StreamWriter sw;
        private Thread checkThread;
        private bool  gegnerischesArrayBekommen = false;
        private bool beginneFeuern = false;       
        private bool gewinnerDa = false;
        private string gegnerischesArray;
        private string lastIp;
        string data;
        Spielfeld spielfeld;
        bool datenEingegeben = false;
        #endregion

        public Schiffeversenken()
        {
            InitializeComponent();

            spielfeld = new Spielfeld();
           
            connected = false;
            
            Thread thS = new Thread(checkSchuss);
            thS.Start();

            Thread thK = new Thread(checkSchussReturn);
            thK.Start();

            Thread thGV = new Thread(checkGewinner);
            thGV.Start();

            MeineLocalIP.Text = "Deine IP: " + Convert.ToString(GetLocalIPAddress());

            MeineLocalIP.Enabled = false;
            textBoxPasswort.UseSystemPasswordChar = true;
          
        }   
        

        
         //Prüft welcher Button geklickt wird und öffnet dann dann das jeweilige Form in ein Panel
         
        void ButtonGeklickt(object sender, EventArgs e)
        {
            Button button = sender as Button;

            
            if (sender == buttonSpielen)
            {

                spielfeld.TopLevel = false;
                canvas.Controls.Add(spielfeld);
                spielfeld.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
                spielfeld.Dock = DockStyle.Fill;
                spielfeld.BringToFront();
                spielfeld.Show();

            }
            
            //Eingegebene Verbindungs-Daten prüfen --> Ob Raspberry-Verbindung möglich ist
            if (sender == buttonStart)
            {
                while (datenEingegeben == false)
                {
                    try
                    {
                        using (var client = new SshClient(comboBoxHost.Text, comboBoxUsername.Text, textBoxPasswort.Text))
                        {
                            client.Connect();

                            if (client.IsConnected)
                            {
                                SshCommand x = client.RunCommand("cd ~");
                                datenEingegeben = true;
                            }
                           
                            client.Disconnect();
                        }
                    }
                    catch { MessageBox.Show("Raspberryverbindung kann nicht hergestellt werden!"); return; }
                }

                spielfeld.host = comboBoxHost.Text;
                spielfeld.username = comboBoxUsername.Text;
                spielfeld.password = textBoxPasswort.Text;


                //Prüft ob man mit einem Client (Spieler) verbunden ist und ob alle Schiffe gesetzt sind

                if (connected == true)
                {
                    if (spielfeld.PrüfeButtonAnzahl() == 16)
                    {
                        
                        sendeDatenZuSpieler(spielfeld.ArrayInString(spielfeld.spielfeldArrButtons));

                        //Wartet bis Gegner mit dem Setzen seiner Schiffe fertig ist
                        while(gegnerischesArrayBekommen == false)
                        {
                            beginneFeuern = true;
                        }
                        
                        spielfeld.ButtonZurücksetzen();
                       
                        //Daten für den SenseHat 
                        spielfeld.FeldInDatei(spielfeld.spielfeldArrButtons);


                        //Der, der auf den anderen warten musste, darf als erstes schießen
                        if (beginneFeuern == true)
                        {
                            spielfeld.schießenErlauben = true;
                            spielfeld.labelÄndernSchießen(true);
                        }
                        else
                        {
                            spielfeld.labelÄndernSchießen(false);
                        }
                                                                                      
                    }
                    else
                    {
                        MessageBox.Show("Setze alle Schiffe!");
                    }
                }
                else { MessageBox.Show("Verbinde dich mit einem anderen Client!"); }
             
            }

            if (sender == buttondNeustart)
            {
                if (ConnectionThread.connections == 2)
                {

                    if (MessageBox.Show("Das Spielfeld und der SenseHat wird bei beiden Spieler zurückgesetzt. " +
                        "Willst du das wirklich?", "ACHTUNG | Das Spielfeld wird zurückgesetzt",
                   MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        spielfeld.senseClean();


                        sendeDatenZuSpieler("ra");
                        spielfeld.Close();
                        spielfeld = new Spielfeld();
                        buttonSpielen.PerformClick();
                    }
                }
                else 
                {
                    MessageBox.Show("Entweder du hast keinen Mitspieler oder du bist nicht der Host.", "Fehler!");
                }


                
                
            }
        }
        private void Schiffeversenken_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (connected)
                {
                    sock.Shutdown(SocketShutdown.Both);
                    sock.Close();
                    checkThread.Abort();
                    connected = false;

                    ns.Close();
                    sr.Close();
                    sw.Close();
                }


                Environment.Exit(0);
                Application.Exit();
            }
            catch { }                                      
        }


        //Prüft empfangene Daten des anderen Spielers
        private void check()
        {

            while (connected)
            {

                try { data = sr.ReadLine(); }
                catch { break; }

                try
                {   //Warten mit obiger While-Schleife wird durch das empfangen des Array verlassen
                    if (gegnerischesArrayBekommen == false)
                    {
                        gegnerischesArray = data;
                        gegnerischesArrayBekommen = true;

                    }

                    //Schuss-Erlaubnis wird empfangen
                    if (data.Substring(0, 2) == "sh")
                    {

                        spielfeld.getroffenOderNicht(data);

                        spielfeld.schießenErlauben = true;

                        spielfeld.labelÄndernSchießen(true);

                    }

                    //Schuss wird vom Gegner zuürckgegeben mit Farbcode -> Einfärben des Spielfeldes (getroffen/ Wasser/ Versenkt)
                    if (data.Substring(0, 2) == "sr")
                    {

                        int r = Convert.ToInt32(data.Substring(5, 3));
                        int g = Convert.ToInt32(data.Substring(8, 3));
                        int b = Convert.ToInt32(data.Substring(11, 3));

                        int x = Convert.ToInt32(data.Substring(3, 1));
                        int y = Convert.ToInt32(data.Substring(4, 1));

                        spielfeld.paintSchüssReturn(Color.FromArgb(r, g, b), x, y);

                    }


                    
                    if (data.Substring(0, 2) == "gw")
                    {
                        spielfeld.gewonnenVerloren("DU HAST GEWONNEN!", true);
                    }


                    if(data.Substring(0,2) == "ra")
                    {
                        //spielfeld.senseClean();                        
                        //spielfeld.Close();
                        //spielfeld = new Spielfeld();
                        //buttonSpielen.PerformClick();



                        if (buttonSpielen.InvokeRequired == true)
                        {
                            buttonSpielen.Invoke((MethodInvoker)delegate { spielfeld.senseClean(); spielfeld.Close(); spielfeld = new Spielfeld(); buttonSpielen.PerformClick(); });
                            
                        }
                        else
                        {
                            spielfeld.senseClean(); 
                            spielfeld.Close(); 
                            spielfeld = new Spielfeld(); 
                            buttonSpielen.PerformClick();

                        }


                    }
                }
                catch { }
                
            }
        }
        //Gesetzter Schuss wird an Gegner geschickt
        private void checkSchuss()
        {
            while (true)
            {
                while (spielfeld.geschossen == false)
                {

                }
                spielfeld.geschossen = false;
                sendeDatenZuSpieler(spielfeld.schuss);
            }
        }

        //Schuss mit Farbcode wird an Gegner geschickt --> (getroffen/ Wasser/ Versenkt)
        private void checkSchussReturn()
        {
            while (true)
            {
                while (spielfeld.gesReturn == false)
                {

                }
                spielfeld.gesReturn = false;
                sendeDatenZuSpieler(spielfeld.koordinatenR);

            }
        }
        private void btnConnect_Click(object sender, EventArgs e)
        {

            //Socket Verbindung wird geschlossen
            if (connected)
            {                
                sock.Shutdown(SocketShutdown.Both);
                sock.Close();
                checkThread.Abort();
                connected = false;
                
                ns.Close();
                sr.Close();
                sw.Close();
            }
            //Socket wird  mit erforderlichen Informationen erstellt
            else 
            {
                IPAddress ipa;
                
                try { ipa = IPAddress.Parse(tbServer.Text); }
                catch
                {
                    MessageBox.Show("Anfrage gesendet.");                    
                    ipa = GetLocalIPAddress();
                }

                IPEndPoint ipep = new IPEndPoint(ipa, 247);
                
                ip = ipa.ToString();
                lastIp = ip;
                
                sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                
                //NetworkStreams zum Lesen und Schreiben des Sockets werden erstellt 
                try
                {
                    sock.Connect(ipep);
                    
                    connected = true;
                    
                    ns = new NetworkStream(sock);
                    sr = new StreamReader(ns);
                    sw = new StreamWriter(ns);
                    checkThread = new Thread(check);
                    checkThread.Start();
                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Verbindungsfehler.\n" + ex.ToString());
                }
            }
        }

        //Thread mit Server wird gestartet
        private void button1_Click(object sender, EventArgs e)
        {
            
            button1.Enabled = false;

            new Thread(() =>
            {
                Thread.CurrentThread.IsBackground = true;
                ThreadedServer ts = new ThreadedServer();
               
            }).Start();
          
            MessageBox.Show("Der Server ist verbindungsbereit.");
          
        }
                    
        private void Schiffeversenken_Load(object sender, EventArgs e)
        {
            buttonSpielen.PerformClick();
        }

        void sendeDatenZuSpieler(string datei)
        {
            try
            {
                sw.WriteLine(datei);
                sw.Flush();
            }
            catch
            {
                MessageBox.Show("Fehler beim Senden.");
            }
        }

        //Wird gefragt, ob man wirklich die LEDs auf dem Sense hat ausschalten will
        //Verbindung wird vorher nochmal geprüft
        private void button2_Click(object sender, EventArgs e)
        {
                       
            if (MessageBox.Show("Dein Sense Hat wird geleert und du wirst deine " +
               "Schiffe nicht mehr sehen!!!","ACHTUNG | Willst du wirklich die LEDs ausmachen?", 
               MessageBoxButtons.YesNo) == DialogResult.Yes)
            {

                try
                {
                    using (var client = new SshClient(comboBoxHost.Text, comboBoxUsername.Text, textBoxPasswort.Text))
                    {
                        client.Connect();

                        if (client.IsConnected)
                        {
                            SshCommand x = client.RunCommand("cd ~");
                            datenEingegeben = true;
                        }

                        client.Disconnect();
                    }
                }
                catch { MessageBox.Show("Raspberryverbindung kann nicht hergestellt werden!"); return; }

               
                spielfeld.host = comboBoxHost.Text;
                spielfeld.username = comboBoxUsername.Text;
                spielfeld.password = textBoxPasswort.Text;

                spielfeld.senseClean();


            }

        }

        //IP4-Adresse wird gesucht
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

        //Gewinner wird geprüft, indem geguckt wird, ob alle Schiffe im eigenem Array zerstört wurden
        //Wenn der Gegner alles versenkt hat, somit gewonnen hat, dann wird ihm das mitgeteilt mit dem Kürzel "gw"
        void checkGewinner()
        {
            while (true)
            {
                if (gewinnerDa == false)
                {
                    int xZähler = 0;

                    for (int i = 0; i < 8; i++)
                        for (int j = 0; j < 8; j++)
                        {
                            if (spielfeld.spielfeldArrButtons[j, i] == "x")
                            {
                                xZähler += 1;
                            }
                        }

                    if (xZähler == 16)
                    {
                        gewinnerDa = true;
                        sendeDatenZuSpieler("gw");

                        spielfeld.gewonnenVerloren("DU HAST VERLOREN!", false);

                    }
                }
            }
                    
        }
       
        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox1.Checked)
            {
                textBoxPasswort.UseSystemPasswordChar = false;
            }
            else
            {
                textBoxPasswort.UseSystemPasswordChar = true;
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Folgende Spielregeln müssen eingehalten werden: " + "\n" + "\n" +
                "1. Die Schiffe dürfen nicht aneinander stoßen." + "\n" +
                "2. Die Schiffe dürfen nicht über Eck gebaut sein oder Ausbuchtungen besitzen. " + "\n" +
                "3. Die Schiffe dürfen auch am Rand liegen. " + "\n" +
                "4. Die Schiffe dürfen nicht diagonal aufgestellt werden.");
        }
    }
}
