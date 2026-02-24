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
	public partial class FileSynchronizer : Form
	{
		public static bool alreadyRunning = false, isMenuOpen = false, isRunnOnce = false, isSetInterval = false, isClose = false;
		int interval = 1;
		public FileSynchronizer()
		{
			InitializeComponent();
		}

		private void Form1_Load(object sender, EventArgs e)
		{
			try
			{
				RefreshGrid();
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
				isRunnOnce = true;
			}
			catch (Exception)
			{
				notifyIcon1.Text = "File Synchronizer [STOP]";
			}
		}

		private void RefreshGrid()
		{
			if (File.Exists(Application.StartupPath + "\\FileSynchronizer.xml"))
			{
				DataSet DS = new DataSet();
				DS.ReadXml(Application.StartupPath + "\\FileSynchronizer.xml");
				DG.DataSource = DS.Tables[0];
				DG.Columns["Status"].Width = 60;
				DG.Columns["Mode"].Width = 60;
				DG.Columns["To"].Width = 165;
				DG.Columns["From"].Width = 165;
			}
		}

		public void SynchFiles(string From, string To, bool isCopyDirectories)
		{
			try
			{
				if (!Directory.Exists(To))
					Directory.CreateDirectory(To);
				if (!Directory.Exists(From))
					Directory.CreateDirectory(From);
				string[] fileEntries = Directory.GetFiles(From);
				foreach (string fileName in fileEntries)
				{
					alreadyRunning = true;
					if (File.Exists(To + fileName.Replace(From, "")))
					{
						DateTime LastWriteTimeFrom = File.GetLastWriteTime(fileName);
						DateTime LastWriteTimeTo = File.GetLastWriteTime(To + fileName.Replace(From, ""));
						if (LastWriteTimeFrom == LastWriteTimeTo) continue;
						if (DateTime.Compare(LastWriteTimeFrom, LastWriteTimeTo) > 0)
						{
							File.SetAttributes(To + fileName.Replace(From, ""), FileAttributes.Normal);
							File.Copy(fileName, To + fileName.Replace(From, ""), true);
							File.SetLastWriteTime(To + fileName.Replace(From, ""), LastWriteTimeFrom);
						}
						else
						{
							File.SetAttributes(fileName, FileAttributes.Normal);
							try
							{
								File.Copy(To + fileName.Replace(From, ""), fileName, true);
								File.SetLastWriteTime(fileName, LastWriteTimeTo);
							}
							catch (Exception)
							{
								notifyIcon1.Text = "File Synchronizer [STOP]";
							}
							File.SetLastWriteTime(fileName, LastWriteTimeTo);
						}
					}
					//else
					//{
					//    File.Copy(fileName, To + fileName.Replace(From, ""), true);
					//}
				}
				if (isCopyDirectories)
				{
					string[] subdirEntries = Directory.GetDirectories(From);
					foreach (string subdir in subdirEntries)
						if ((File.GetAttributes(subdir) & FileAttributes.ReparsePoint) != FileAttributes.ReparsePoint)
						{
							if (!Directory.Exists(To + subdir.Replace(From, "")))
								Directory.CreateDirectory(To + subdir.Replace(From, ""));
							SynchFiles(subdir, To + subdir.Replace(From, ""), true);
						}

					subdirEntries = Directory.GetDirectories(To);
					foreach (string subdir in subdirEntries)
						if ((File.GetAttributes(subdir) & FileAttributes.ReparsePoint) != FileAttributes.ReparsePoint)
						{
							if (!Directory.Exists(From + subdir.Replace(To, "")))
								Directory.CreateDirectory(From + subdir.Replace(To, ""));
							SynchFiles(subdir, From + subdir.Replace(To, ""), true);
						}
				}
			}
			catch (Exception)
			{
				notifyIcon1.Text = "File Synchronizer [STOP]";
			}
		}

		private void StartSynchronization()
		{
			try
			{
				if (!alreadyRunning) return;
				alreadyRunning = false;
				XmlReader xmlrdr = null;
				XmlReaderSettings readerSetting = new XmlReaderSettings();
				readerSetting.ProhibitDtd = false;
				if (File.Exists(Application.StartupPath + "\\FileSynchronizer.xml"))
					xmlrdr = XmlReader.Create(Application.StartupPath + "\\FileSynchronizer.xml", readerSetting);
				while (xmlrdr.Read())
				{
					if (xmlrdr.NodeType == XmlNodeType.Element && xmlrdr.Name.Equals("Path"))
					{
						if (!xmlrdr.GetAttribute("Status").Equals("Running")) continue;
						notifyIcon1.Text = "File Synchronizer [RUNNING]";
						SynchFiles(xmlrdr.GetAttribute("From"), xmlrdr.GetAttribute("To"), true);
						if (xmlrdr.GetAttribute("Mode").Trim().Equals("TwoWay"))
							SynchFiles(xmlrdr.GetAttribute("To"), xmlrdr.GetAttribute("From"), true);
						notifyIcon1.Text = "File Synchronizer [STOP]";
					}
				}
				xmlrdr.Close();
			}
			catch (Exception)
			{
				notifyIcon1.Text = "File Synchronizer [STOP]";
			}
		}

		private void timer1_Tick(object sender, EventArgs e)
		{
			try
			{
				if (!isSetInterval && this.Visible)
				{
					this.Visible = false;
					return;
				}
				timer1.Interval = (interval == 0) ? 1 : interval * 1000 * 60;
				if (isMenuOpen) return;
				alreadyRunning = true;
				stopToolStripMenuItem.Checked = isRunnOnce;
				if (isRunnOnce) timer1.Stop();
				if (!stopToolStripMenuItem.Checked) StartSynchronization();
			}
			catch (Exception)
			{
				notifyIcon1.Text = "File Synchronizer [STOP]";
			}
		}

		private void stopToolStripMenuItem_Click(object sender, EventArgs e)
		{
			timer1.Stop();
			stopToolStripMenuItem.Checked = !stopToolStripMenuItem.Checked;
			if (!stopToolStripMenuItem.Checked)
			{
				isRunnOnce = false;
				timer1.Start();
			}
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
			exitToolStripMenuItem_Click(null, null);
		}

		private void setSynchronizeIntervalToolStripMenuItem_Click(object sender, EventArgs e)
		{
			isSetInterval = stopToolStripMenuItem.Checked = this.TopMost = this.Visible = true;
		}

		private void maskedTextBox1_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Enter)
			{
				interval = int.Parse(maskedTextBox1.Text.Trim());
				Microsoft.Win32.Registry.SetValue(Application.UserAppDataRegistry.ToString(), "TimeInterval", maskedTextBox1.Text.Trim());
				isSetInterval = this.TopMost = this.Visible = false;
				timer1.Interval = (interval == 0) ? 1 : interval * 1000 * 60;
			}
			else if (e.KeyCode == Keys.Escape) this.Visible = false;
		}

		private void runOnceToolStripMenuItem_Click(object sender, EventArgs e)
		{
			alreadyRunning = isRunnOnce = true;
			stopToolStripMenuItem.Checked = true;
			StartSynchronization();
		}

		private void Form1_FormClosing(object sender, FormClosingEventArgs e)
		{
			if (!isClose && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true;
			this.Visible = false;
		}

		private void DG_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
		{
			if (e.RowIndex == -1 || e.ColumnIndex == -1) return;
			
		}

		private void refreshListToolStripMenuItem_Click(object sender, EventArgs e)
		{
			RefreshGrid();
		}
	}
}