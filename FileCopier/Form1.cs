using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.IO;
using System.Xml;
using System.Reflection;
using Microsoft.Win32;

namespace FileCopier
{
    public partial class Form1 : Form
    {
        static bool alreadyRunning = false, isStop = false, isMenuOpen = false, isRunnOnce = false, isSetInterval = false, isClose = false;
        int interval = 1;
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                isRunnOnce = true;
                string strInterval = Microsoft.Win32.Registry.GetValue(Application.UserAppDataRegistry.ToString(), "TimeInterval", "NULL").ToString();
                if (strInterval.Equals("NULL"))
                {
                    strInterval = "1000";
                    Microsoft.Win32.Registry.SetValue(Application.UserAppDataRegistry.ToString(), "TimeInterval", strInterval);
                }
                maskedTextBox1.Text = strInterval;
                interval = int.Parse(strInterval);
                Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
                Application.OpenForms[0].Text,
                Application.ExecutablePath);
                alreadyRunning = false;
                timer1.Start();
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public static void SynchFiles(string Location1, string Location2, bool isCopyDirectories)
        {
            try
            {
                if (!Directory.Exists(Location2))
                    Directory.CreateDirectory(Location2);
                if (!Directory.Exists(Location1))
                    Directory.CreateDirectory(Location1);
                string[] fileEntries = Directory.GetFiles(Location1);
                foreach (string fileName in fileEntries)
                {
                    if (File.Exists(Location2 + fileName.Replace(Location1, "")))
                    {
                        DateTime LastWriteTimeLocation1 = File.GetLastWriteTime(fileName);
                        DateTime LastWriteTimeLocation2 = File.GetLastWriteTime(Location2 + fileName.Replace(Location1, ""));
                        if (LastWriteTimeLocation1 == LastWriteTimeLocation2) continue;
                        if (DateTime.Compare(LastWriteTimeLocation1, LastWriteTimeLocation2) > 0)
                        {
                            File.SetAttributes(Location2 + fileName.Replace(Location1, ""), FileAttributes.Normal);
                            File.Copy(fileName, Location2 + fileName.Replace(Location1, ""), true);
                            File.SetLastWriteTime(Location2 + fileName.Replace(Location1, ""), LastWriteTimeLocation1);
                        }
                        else
                        {
                            File.SetAttributes(fileName, FileAttributes.Normal);
                            try
                            {
                                File.Copy(Location2 + fileName.Replace(Location1, ""), fileName, true);
                                File.SetLastWriteTime(fileName, LastWriteTimeLocation2);
                            }
                            catch (Exception) { }
                            File.SetLastWriteTime(fileName, LastWriteTimeLocation2);
                        }
                    }
                    else
                    {
                        File.Copy(fileName, Location2 + fileName.Replace(Location1, ""), true);
                    }
                }
                if (isCopyDirectories)
                {
                    string[] subdirEntries = Directory.GetDirectories(Location1);
                    foreach (string subdir in subdirEntries)
                        if ((File.GetAttributes(subdir) & FileAttributes.ReparsePoint) != FileAttributes.ReparsePoint)
                        {
                            if (!Directory.Exists(Location2 + subdir.Replace(Location1, "")))
                                Directory.CreateDirectory(Location2 + subdir.Replace(Location1, ""));
                            SynchFiles(subdir, Location2 + subdir.Replace(Location1, ""), true);
                        }

                    subdirEntries = Directory.GetDirectories(Location2);
                    foreach (string subdir in subdirEntries)
                        if ((File.GetAttributes(subdir) & FileAttributes.ReparsePoint) != FileAttributes.ReparsePoint)
                        {
                            if (!Directory.Exists(Location1 + subdir.Replace(Location2, "")))
                                Directory.CreateDirectory(Location1 + subdir.Replace(Location2, ""));
                            SynchFiles(subdir, Location1 + subdir.Replace(Location2, ""), true);
                        }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private static void StartSynchronization()
        {
            try
            {
                if (!alreadyRunning) return;
                alreadyRunning = false;
                XmlReader xmlrdr = null;
                XmlReaderSettings readerSetting = new XmlReaderSettings();
                readerSetting.ProhibitDtd = false;
                if (File.Exists(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location).ToString() + "\\MISConfig.xml"))
                {
                    xmlrdr = XmlReader.Create(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location).ToString() + "\\MISConfig.xml", readerSetting);
                }
                while (xmlrdr.Read())
                {
                    xmlrdr.MoveToElement();
                    if (xmlrdr.NodeType == XmlNodeType.Element && xmlrdr.Name == "path")
                    {
                        if (xmlrdr.HasAttributes)
                        {
                            xmlrdr.MoveToFirstAttribute();
                            if (xmlrdr.Name == "Location1")
                            {
                                string Location1 = "", Location2 = "";
                                Location1 = xmlrdr.GetAttribute(0);
                                xmlrdr.MoveToNextAttribute();
                                if (xmlrdr.Name == "Location2")
                                    Location2 = xmlrdr.GetAttribute(1);
                                SynchFiles(Location1, Location2, true);
                                SynchFiles(Location2, Location1, true);
                            }

                        }
                    }
                }
                xmlrdr.Close();
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                timer1.Start();
                this.Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                this.Visible = true;
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (!isSetInterval && this.Visible)
            {
                this.Visible = false;
                return;
            }
            timer1.Interval = interval * 1000 * 60;
            if (isStop || isMenuOpen) return;
            alreadyRunning = true;
            StartSynchronization();
            if (isRunnOnce) stopToolStripMenuItem_Click(null, null);
        }

        private void startToolStripMenuItem_Click(object sender, EventArgs e)
        {
            isStop = false;
            isRunnOnce = false;
        }

        private void stopToolStripMenuItem_Click(object sender, EventArgs e)
        {
            isStop = true;
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            isClose = true;
            Close();
        }

        private void contextMenuStrip1_MouseHover(object sender, EventArgs e)
        {
            isMenuOpen = true;
        }

        private void contextMenuStrip1_MouseLeave(object sender, EventArgs e)
        {
            isMenuOpen = false;
        }

        private void contextMenuStrip1_MouseClick(object sender, MouseEventArgs e)
        {
            isMenuOpen = true;
        }

        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
        {
            isMenuOpen = true;
        }

        private void contextMenuStrip1_Closed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            isMenuOpen = false;
        }

        private void uninstallToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
                Application.OpenForms[0].Text,
                "");
            this.Close();
        }

        private void setSynchronizeIntervalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            isSetInterval = isStop = this.TopMost = this.Visible = true;
        }

        private void maskedTextBox1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                interval = int.Parse(maskedTextBox1.Text.Trim());
                Microsoft.Win32.Registry.SetValue(Application.UserAppDataRegistry.ToString(), "TimeInterval", maskedTextBox1.Text.Trim());
                isSetInterval = isStop = this.TopMost = this.Visible = false;
                timer1.Interval = interval * 1000 * 60;
            }
            else if (e.KeyCode == Keys.Escape) this.Visible = false;
        }

        private void runOnceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            alreadyRunning = isRunnOnce = true;
            isStop = false;
            StartSynchronization();
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!isClose && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true;
            this.Visible = false;
        }
    }
}