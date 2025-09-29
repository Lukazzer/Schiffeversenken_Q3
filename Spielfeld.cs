using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.IO;
using Renci.SshNet;
using System.Net.Sockets;
using System.Threading;
using System.Net;

namespace SchiffeversenkenRaspberryProjekt
{
    public partial class Spielfeld : Form
    {

        
        public Spielfeld()
        {
            InitializeComponent();

            
        }
        
        public double mausPositionSchießenX;
        public double mausPositionSchießenY;

        List<Rectangle> schüsse = new List<Rectangle>();
        List<Rectangle> schüsseR = new List<Rectangle>();

        Color coloRSchüsse;

        public string host;
        public string username;
        public string password;
      
        public bool schießenErlauben = false;
        
        public bool geschossen = false;

        bool painRS = false;
        public bool gesReturn = false;

        public string koordinatenR;

        public string schuss;

        List<Point> startPos = new List<Point>();

        public string[,] spielfeldArrButtons = new string[8, 8];

        public string[,] spielfeldArrSchüsse = new string[8, 8];

        Button buttonS;
        Pen Stift = new Pen(Color.Black);
        Graphics g = null;
        private Point MouseDownLocation;
        double XposNull;
        double YposNull;

        List<Button> schiffe = new List<Button>();


        //Spielfeld wird gezeichnet, sowie eigene Schüsse werden eingezeichnet
        private void canvas_Paint(object sender, PaintEventArgs e)
        {

            Stift.Width = 2;
            g = canvas.CreateGraphics();
            drawLine();
            

            if (painRS == true)
            {
                Brush brush = new SolidBrush(coloRSchüsse);

                for (int i = 0; i < schüsseR.Count; i++)
                {

                    g.FillRectangle(brush, schüsseR[i]);
                }


            }


        }
        //Spielfeld wird mit der Paint-Funktion gzeichnet
        private void drawLine()
        {
            for (int t = 0; t < 480; t += 60)
            {

                for (int i = 0; i < 480; i += 60)
                {
                    g.DrawRectangle(Stift, i, t, 60, 60);
                }
            }
        }
        private void Spielfeld_Load(object sender, EventArgs e)
        {
            canvas.Refresh();
            ButtonsTagen();
            ButtonStartPos();
        }

        //Startpositionen werden gespeichert, sowie die Schiffe, um diese Später alle anzusprechen
        void ButtonStartPos()
        {
            startPos.Add(button1.Location);
            startPos.Add(button2.Location);
            startPos.Add(button3.Location);
            startPos.Add(button4.Location);
            startPos.Add(button5.Location);
            startPos.Add(button6.Location);
            startPos.Add(button7.Location);

            schiffe.Add(button1);
            schiffe.Add(button2);
            schiffe.Add(button3);
            schiffe.Add(button4);
            schiffe.Add(button5);
            schiffe.Add(button6);
            schiffe.Add(button7);

        }

        //Buttons werden nach ihrer Länge getaggt und Arrays werden mit Platzhalter gefüllt 
        void ButtonsTagen()
        {
            button1.Tag = "2";
            button2.Tag = "2";
            button3.Tag = "2";

            button4.Tag = "4";
            button5.Tag = "4";

            button6.Tag = "1";
            button7.Tag = "1";

            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                    spielfeldArrButtons[i, j] = "0";

            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                    spielfeldArrSchüsse[i, j] = "0";
        }

        //Position der Buttons beim Verschieben der Maus 
        private void button_MouseDown(object sender, MouseEventArgs e)
        {

            buttonS = sender as Button;
           
            ButtonPositionBerechnen();

            ButtonArrayLöschen();

            if (e.Button == System.Windows.Forms.MouseButtons.Left)
            {
                MouseDownLocation = e.Location;
            }
        }
        //Position der Buttons beim Verschieben mit der Maus 
        private void button_MouseMove(object sender, MouseEventArgs e)
        {

            if (e.Button == System.Windows.Forms.MouseButtons.Left)
            {
                buttonS.Left = e.X + buttonS.Left - MouseDownLocation.X;
                buttonS.Top = e.Y + buttonS.Top - MouseDownLocation.Y;
           
                ButtonPositionBerechnen();
            }
        }

        //Position der Buttons wird so angepasst, damit diese an das gezeichnete Spielfeld anddocken können 
        void ButtonPositionBerechnen()
        {

            int ButtonBreite = buttonS.Width;
            int ButtonHöhe = buttonS.Height;

            int buttonXpos = buttonS.Location.X;
            int buttonYpos = buttonS.Location.Y;

            int startX = canvas.Location.X;
            int startY = canvas.Location.Y;


            XposNull = (((buttonXpos - startX) / 60D) * 60D) / 60D;
            YposNull = (((buttonYpos - startY) / 60D) * 60D) / 60D;           
        }

        //Beim loslassen der Buttons wird geprüft, ob der Button dort setzbar ist, wenn nicht 
        //wird er an die StartPosition geschickt
        private void button_MouseUp(object sender, MouseEventArgs e)
        {
            buttonS.Left = Convert.ToInt32(XposNull) * 60 + canvas.Location.X;
            buttonS.Top = Convert.ToInt32(YposNull) * 60 + canvas.Location.Y;

            try
            {
                ButtonInArray();

            }
            catch
            {
                buttonS.Location = startPos[buttonS.TabIndex - 1];

            }
        }
        //Buttons werden in Array gespeichert mit ihrer jewiligen Tag-Nummer (Länge des Schiffs)
        // Spielfeld wird in Array abgebildet
        void ButtonInArray()
        {

            int x = Convert.ToInt32(XposNull);
            int y = Convert.ToInt32(YposNull);

            if (PlatzPrüfen(x, y, Convert.ToInt32(buttonS.Tag)) == false)
            {
                throw new IndexOutOfRangeException();
            }

            if (buttonS.Tag.ToString() == "2")
            {

                if (spielfeldArrButtons[x, y] == "0" && spielfeldArrButtons[x, y + 1] == "0")
                {

                    spielfeldArrButtons[x, y] = "2";
                    spielfeldArrButtons[x, y + 1] = "2";


                }
                else
                {
                    buttonS.Location = startPos[buttonS.TabIndex - 1];                    
                    return;
                }

            }

            if (buttonS.Tag.ToString() == "4")
            {
                if (spielfeldArrButtons[x, y] == "0" && spielfeldArrButtons[x + 1, y] == "0"
                    && spielfeldArrButtons[x + 2, y] == "0" && spielfeldArrButtons[x + 3, y] == "0")
                {

                    spielfeldArrButtons[x, y] = "4";
                    spielfeldArrButtons[x + 1, y] = "4";
                    spielfeldArrButtons[x + 2, y] = "4";
                    spielfeldArrButtons[x + 3, y] = "4";
                }
                else
                {
                    buttonS.Location = startPos[buttonS.TabIndex - 1];

                    return;
                }
            }

            if (buttonS.Tag.ToString() == "1")
            {
                if (spielfeldArrButtons[x, y] == "0")
                    spielfeldArrButtons[x, y] = "1";
                else
                {
                    buttonS.Location = startPos[buttonS.TabIndex - 1];

                    return;
                }


            }           
        }

        //Regel von Schiffeversenken wird geprüft --> Eins frei zwischen Schiffen / Nicht über Eck setzen
        bool PlatzPrüfen(int x, int y, int buttonLänge)
        {
            int test = 0; ;

            var rechts = new Action(() => { x += 1; try { if (spielfeldArrButtons[x, y] != "0") { test += 1; } } catch { } });
            var links = new Action(() => { x -= 1; try { if (spielfeldArrButtons[x, y] != "0") { test += 1; } } catch { } });
            var hoch = new Action(() => { y -= 1; try { if (spielfeldArrButtons[x, y] != "0") { test += 1; } } catch { } });
            var runter = new Action(() => { y += 1; try { if (spielfeldArrButtons[x, y] != "0") { test += 1; } } catch { } });

            if (buttonLänge == 2)
            {
                hoch();
                rechts();
                runter();
                runter();
                runter();
                links();
                links();
                hoch();
                hoch();
                hoch();

                if (test == 0)
                {

                    return true;
                }

            }

            if (buttonLänge == 1)
            {
                hoch();
                rechts();
                runter();
                runter();
                links();
                links();
                hoch();
                hoch();


                if (test == 0)
                {

                    return true;
                }

            }

            if (buttonLänge == 4)
            {
                hoch();
                rechts();
                rechts();
                rechts();
                rechts();
                runter();
                runter();
                links();
                links();
                links();
                links();
                links();
                hoch();
                hoch();

                if (test == 0)
                {

                    return true;

                }

            }

            return false;

        }

        void ButtonArrayLöschen()
        {

            try
            {
                int x = Convert.ToInt32(XposNull);
                int y = Convert.ToInt32(YposNull);


                if (buttonS.Tag.ToString() == "2")
                {
                    spielfeldArrButtons[x, y] = "0";
                    spielfeldArrButtons[x, y + 1] = "0";

                }

                if (buttonS.Tag.ToString() == "4")
                {
                    spielfeldArrButtons[x, y] = "0";
                    spielfeldArrButtons[x + 1, y] = "0";
                    spielfeldArrButtons[x + 2, y] = "0";
                    spielfeldArrButtons[x + 3, y] = "0";
                }

                if (buttonS.Tag.ToString() == "1")
                {
                    spielfeldArrButtons[x, y] = "0";

                }
          
            }
            catch { }
        }
        public int PrüfeButtonAnzahl()
        {
           
            int buttonAnzahl = 0;

            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                    if (spielfeldArrButtons[i, j] != "0")
                        buttonAnzahl++; ;

            return buttonAnzahl;

        }                   
        public void ButtonZurücksetzen()
        {
            button1.Location = startPos[0];
            button2.Location = startPos[1];
            button3.Location = startPos[2];
            button4.Location = startPos[3];
            button5.Location = startPos[4];
            button6.Location = startPos[5];
            button7.Location = startPos[6];


            for (int i = 0; i <= 6; i++)
            {
                schiffe[i].Enabled = false;

            }            
        }
        public string ArrayInString(string[,] array)
        {
            string arrayString = "";

            for (int i = 0; i < 8; i++)
            {
                for (int j = 0; j < 8; j++)
                {

                    arrayString += array[j, i];
                }
            }

            return arrayString;

                   
        }

        /*Das Array mit den gesetzten Buttons im String wird in eine Text-Datei geschrieben,
         * diese wird mithilfe einem SSH-Befehl an den Raspberry geschickt.
         * 
         * Dann wird eine Python-Datei, mit den Befehlen um den SenseHat zu füllen, an den
         * Raspberry geschickt und diese wird auf dem Raspberry gestartet
         * 
         */
        public void FeldInDatei(string[,] array)
        {

            try
            {
                using (var sw = new StreamWriter("testDatei.txt"))
                {
                    for (int i = 0; i < 8; i++)
                    {
                        for (int j = 0; j < 8; j++)
                        {
                            if (i == 7 && j == 7)
                                sw.Write(array[j, i]);
                            else
                            {

                                sw.Write(array[j, i] + ",");
                            }


                        }

                    }
                    sw.Flush();
                    sw.Close();
                }
            }
            catch { MessageBox.Show("Auf Datei wird schon zugegriffen!."); }

            try
            {
                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("testDatei.txt"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/testDatei.txt");
                        client.Disconnect();

                    }
                }

                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("pythonPixel.py"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/pythonPixel.py");
                        client.Disconnect();

                    }
                }


                using (var client = new SshClient(host, username, password))
                {
                    client.Connect();
                    client.RunCommand("python /home/pi/Desktop/pythonPixel.py");
                    client.Disconnect();
                }

            }
            catch { MessageBox.Show("Raspberry ist nicht erreichbar."); }

        }

        //Zeichnet die Schüsse in das eigene Spielfeld (getroffen/ Wasser/ versenkt)
        public void paintSchüssReturn(Color c, int x, int y)
        {
            x *= 60;
            y *= 60;


            Brush brush = new SolidBrush(c);

            coloRSchüsse = c;

            Rectangle rec = new Rectangle(x + 2, y + 2, 56, 56);

            g.FillRectangle(brush, rec);

            schüsseR.Add(rec);

            canvas.Paint += new PaintEventHandler(canvas_Paint);

        }

        //Hier wird geprüft, ob der Schuss des Gegners getroffen hat und dann wird der Koordinaten-String
        //mit den jeweiligen RGB farben ergänt bzw. wo der Schuss gelandet ist

        //Diese Informationen werden dann zum Teil auch wieder an den Raspberry geschickt. Selbes Prinzip wie oben beschrieben.
        public void getroffenOderNicht(string koordinaten)
        {
            int x = Convert.ToInt32(koordinaten.Substring(2, 1));
            int y = Convert.ToInt32(koordinaten.Substring(3, 1));
            int xh = Convert.ToInt32(koordinaten.Substring(2, 1)); // hilfsvariable wird im programm verändert
            int yh = Convert.ToInt32(koordinaten.Substring(3, 1)); // hilfsvariable wird im programm verändert
            Boolean v = true;   // versenkt - im Programm wird auf nicht versenkt geprüft

            if (spielfeldArrButtons[x, y] == "0")    // Wasser
            {
                koordinaten += "083134139";
                koordinaten = "srw" + koordinaten.Substring(2, koordinaten.Length - 2);

            }
            if (spielfeldArrButtons[x, y] != "0")
            {
                //spielfeldArrButtons[x, y] = "x";   // treffer setzen // nach unten verschoben, da sonst
                                                                       //letzter Treffer nicht mehr gezeichnet wird

                // nach rechts suchen, ob alles x
                if (xh < 7)
                {
                    while (spielfeldArrButtons[xh + 1, y] != "0" & xh < 7)
                    {
                        if (spielfeldArrButtons[xh + 1, y] != "x") v = false;
                        xh += 1;
                        if (xh == 7) break;
                    }
                }
                // nach links suchen, ob alles x
                xh = x;  // neu setzen da oben verändert
                if (xh > 0)
                {
                    while (spielfeldArrButtons[xh - 1, y] != "0" & xh > 0)
                    {
                        if (spielfeldArrButtons[xh - 1, y] != "x") v = false;
                        xh -= 1;
                        if (xh == 0) break;
                    }
                }
                // nach unten suchen, ob alles x
                if (yh < 7)
                {
                    while (spielfeldArrButtons[x, yh + 1] != "0" & yh < 7)
                    {
                        if (spielfeldArrButtons[x, yh + 1] != "x") v = false;
                        yh += 1;
                        if (yh == 7) break;
                    }
                }
                // nach links suchen, ob alles x
                yh = y;  // neu setzen da oben verändert
                if (yh > 0)
                {
                    while (spielfeldArrButtons[x, yh - 1] != "0" & yh > 0)
                    {
                        if (spielfeldArrButtons[x, yh - 1] != "x") v = false;
                        yh -= 1;
                        if (yh == 0) break;
                    }
                }
                if (v)  // versenkt
                {
                    koordinaten += "255127063";
                    koordinaten = "srv" + koordinaten.Substring(2, koordinaten.Length - 2);
                }
                else // nicht versenkt
                {
                    koordinaten += "138043226";
                    koordinaten = "srt" + koordinaten.Substring(2, koordinaten.Length - 2);
                }
            }
            koordinatenR = koordinaten;
            gesReturn = true;


            try
            {
                using (var sw = new StreamWriter("testSchuss.txt"))
                {

                    sw.WriteLine(koordinaten);
                    sw.Flush();
                    sw.Close();
                }
            }
            catch { MessageBox.Show("Auf Datei wird schon zugegriffen!."); }

            try
            {
                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("testSchuss.txt"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/testSchuss.txt");
                        client.Disconnect();

                    }
                }

                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("pythonSchuss.py"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/pythonSchuss.py");
                        client.Disconnect();

                    }
                }


                using (var client = new SshClient(host, username, password))
                {
                    client.Connect();
                    client.RunCommand("python /home/pi/Desktop/pythonSchuss.py");
                    client.Disconnect();
                }

            }
            catch { MessageBox.Show("Raspberry ist nicht erreichbar."); }

            if (spielfeldArrButtons[x, y] != "0")  //kann oben nicht gesetzt werden, da sonst letzter Treffer nicht 
            {                                      //mehr gezeichnet wird
                spielfeldArrButtons[x, y] = "x";    // treffer setzen
            }
        }

            public void labelÄndernSchießen(bool darfst)
        {
            if (darfst)
            {
                if (label7.InvokeRequired == true)
                    label7.Invoke((MethodInvoker)delegate { label7.Text = "Du darfst feuern!"; });

                else
                    label7.Text = "Du darfst feuern!";
            }
            else
            {
                if (label7.InvokeRequired == true)
                    label7.Invoke((MethodInvoker)delegate { label7.Text = "Dein Gegner feuert!"; });

                else
                    label7.Text = "Dein Gegner feuert!";
            }
        }


        //Schüsse werden in das Spielfeld gezeichnet
        private void canvas_Click(object sender, EventArgs e)
        {

            if (schießenErlauben)
            {
                int x;
                int y;

                x = Convert.ToInt32(Math.Truncate(mausPositionSchießenX) * 60);
                y = Convert.ToInt32(Math.Truncate(mausPositionSchießenY) * 60);

                if (mausPositionSchießenX < 8 && mausPositionSchießenX > 0 && mausPositionSchießenY < 8 && mausPositionSchießenY > 0)
                {
                   

                    spielfeldArrSchüsse[x / 60, y / 60] = "s";

                    schießenErlauben = false;

                    label7.Text = "Deine Gegner feuert!";

                    schuss = "sh" + Convert.ToString(x/60) + Convert.ToString(y/60);
                    
                    geschossen = true;

                }                        
            }
        }
        //Mausposition wird so umgerrechnet, dass immmer das komplette Feld gewertet wird, wo mit der Maus geklickt wurde
        private void canvas_MouseMove(object sender, MouseEventArgs e)
        {
          if (schießenErlauben)
          {

            Point p = this.PointToClient(Cursor.Position);
            mausPositionSchießenX = (((p.X - canvas.Location.X) / 60D) * 60D) / 60D;
            mausPositionSchießenY = (((p.Y - canvas.Location.Y) / 60D) * 60D) / 60D;
        
           }
        } 
        

        //Gewonnen oder Verloren erscheint auf dem SenseHat und im jeweligem Programm
        //Verfahren der Datenübertragung wie oben geschrieben.

        public void gewonnenVerloren(string text, bool gewonnen)
        {
            if (gewonnen == true)
            {
                if (label7.InvokeRequired == true)
                {
                    label7.Invoke((MethodInvoker)delegate { label7.Text = "GEWONNEN!"; });
                    canvas.Invoke((MethodInvoker)delegate { label7.Enabled = false; });
                }
                else
                {
                    label7.Text = "GEWONNEN!";
                    canvas.Enabled = false;
                }
                    
            }
            else
            {
                if (label7.InvokeRequired == true)
                {
                    label7.Invoke((MethodInvoker)delegate { label7.Text = "VERLOREN!"; });
                    canvas.Invoke((MethodInvoker)delegate { label7.Enabled = false; });
                }
                else
                {
                    label7.Text = "VERLOREN";
                    canvas.Enabled = false;
                }
            }


            try
            {
                using (var sw = new StreamWriter("testNachricht.txt"))
                {

                    sw.WriteLine(text);
                    sw.Flush();
                    sw.Close();
                }
            }
            catch { MessageBox.Show("Auf Datei wird schon zugegriffen!."); }

            try
            {
                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("testNachricht.txt"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/testNachricht.txt");
                        client.Disconnect();

                    }
                }

                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("pythonNachricht.py"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/pythonNachricht.py");
                        client.Disconnect();

                    }
                }


                using (var client = new SshClient(host, username, password))
                {
                    client.Connect();
                    client.RunCommand("python /home/pi/Desktop/pythonNachricht.py");
                    client.Disconnect();
                }

            }
            catch { MessageBox.Show("Raspberry ist nicht erreichbar."); }


           

        }

        //LEDs auf dem Sense hat werden ausgstellt.
        public void senseClean()
        {
            try
            {
                using (var client = new SftpClient(host, username, password))
                {
                    using (Stream stream = File.OpenRead("pythonClean.py"))
                    {
                        client.Connect();
                        client.UploadFile(stream, "/home/pi/Desktop/pythonClean.py");
                        client.Disconnect();

                    }
                }


                using (var client = new SshClient(host, username, password))
                {
                    client.Connect();
                    client.RunCommand("python /home/pi/Desktop/pythonClean.py");
                    client.Disconnect();
                }
            }
            catch
            {
                MessageBox.Show("Der SenseHat hat konnte nicht geleert werden.");
            }
        }
    }
}


