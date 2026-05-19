using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace 石油管道检测上位机
{
    class LogManager
    {
        private static string logPath = string.Empty;
        /// <summary>
        /// 保存日志的文件夹
        /// </summary>
        public static string LogPath
        {
            get
            {
                if (logPath == string.Empty)
                {
                    //  if (System.Web.HttpContext.Current == null)
                    // Windows Forms 应用
                     logPath = AppDomain.CurrentDomain.BaseDirectory;
                  //  logPath = LogManager.GetAppConfig("logPath");
                    //else
                    //    // Web 应用
                    //    logPath = AppDomain.CurrentDomain.BaseDirectory + @"bin\";
                }
                return logPath;
            }
            set { logPath = value; }
        }

        private static string logFielPrefix = string.Empty;
        /// <summary>
        /// 日志文件前缀
        /// </summary>
        public static string LogFielPrefix
        {
            get { return logFielPrefix; }
            set { logFielPrefix = value; }
        }

        /// <summary>
        /// 写日志
        /// </summary>
        public static void WriteLog(string logFile, string msg)
        {
            try
            {
                System.IO.StreamWriter sw = System.IO.File.AppendText(
                    LogPath + LogFielPrefix + logFile + " " +
                    DateTime.Now.ToString("yyyyMMdd") + ".Log"
                    );
                sw.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg);
                sw.Close();
            }
            catch
            {
            }
        }

        /// <summary>
        /// 写日志
        /// </summary>
        public static void WriteLog(LogFile logFile, string msg)
        {
            WriteLog(logFile.ToString(), msg);
        }
       
        /// <summary>
        /// 写日志
        /// </summary>
        public static void Info(string msg)
        {
            WriteLog("", msg);
        }

        ///<summary> 
        ///返回*.exe.config文件中appSettings配置节的value项  
        ///</summary> 
        ///<param name="strKey"></param> 
        ///<returns></returns> 
        public static string GetAppConfig(string strKey)
        {
            try
            {
                string file = System.Windows.Forms.Application.ExecutablePath;
                Configuration config = ConfigurationManager.OpenExeConfiguration(file);
                foreach (string key in config.AppSettings.Settings.AllKeys)
                {
                    if (key == strKey)
                    {
                        return config.AppSettings.Settings[strKey].Value.ToString();
                    }
                }
            }
            catch (Exception ex)
            {

                //if (strTiaoShi == "是")
                //    MessageBox.Show(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
                // LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
            return null;
        }

        public static string SetAppConfig(string strKey, String value)
        {
            try
            {
                string file = System.Windows.Forms.Application.ExecutablePath;
                Configuration config = ConfigurationManager.OpenExeConfiguration(file);
                foreach (string key in config.AppSettings.Settings.AllKeys)
                {
                    if (key == strKey)
                    {
                        config.AppSettings.Settings[strKey].Value = value;
                        config.Save();
                        break;
                    }
                }
                ConfigurationManager.RefreshSection("appSettings");

            }
            catch (Exception ex)
            {

                //if (strTiaoShi == "是")
                //    MessageBox.Show(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
                // LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
            return null;
        }

        public void InputNumber(KeyPressEventArgs e)
        {
            //如果输入的不是数字键，也不是回车键、Backspace键，则取消该输入
            if (!(Char.IsNumber(e.KeyChar)) && e.KeyChar != (char)13 && e.KeyChar != (char)8)
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// 判断字符串是否是数字
        /// </summary>
        //public static bool IsNumber(string s)
        //{
        //    //if (string.IsNullOrWhiteSpace(s)) return false;
        //    //const string pattern = "^[0-9]*$";
        //    //Regex rx = new Regex(pattern);
        //    //return rx.IsMatch(s);
            
        //}

        /// <summary>
        /// CRC16
        /// </summary>
        /// <param name="crcbuf"></param>
        /// <returns></returns>
        public static byte[] CRCCalc(byte[] crcbuf, int len,int offset)
        {
            byte[] creren = new byte[2];
            //计算并填写CRC校验码
            int crc = 0xffff;
            // int len = crcbuf.Length;
            for (int n = offset; n < len; n++)
            {
                byte i;
                crc = crc ^ crcbuf[n];
                for (i = 0; i < 8; i++)
                {
                    int TT;
                    TT = crc & 1;
                    crc = crc >> 1;      //右移1位
                    crc = crc & 0x7fff;  //高位补0
                    if (TT == 1)         //如果移出位为 1, CRC 寄存器与多项式A001 ( 1010 0000 0000 0001) 进行异或
                    {
                        crc = crc ^ 0xa001;
                    }
                    crc = crc & 0xffff;
                }

            }
            string[] redata = new string[2];
            redata[0] = Convert.ToString((byte)((crc & 0xff)), 16);
            redata[1] = Convert.ToString((byte)((crc >> 8) & 0xff), 16);
            creren[0] = (byte)((crc & 0xff));     //低8位    高、低字节进行交换
            creren[1] = (byte)((crc >> 8) & 0xff);//高8位 
            return creren;
            //return FormatHEX(redata[0]) + " " + FormatHEX(redata[1]);
        }

        //密钥45067819
        private static byte[] _rgbKey = ASCIIEncoding.ASCII.GetBytes("45067819");
        private static byte[] _rgbIV =  ASCIIEncoding.ASCII.GetBytes("45067819");

        /// <summary>
        /// 16位MD5加密
        /// </summary>
        /// <param name="source">需要加密的明文字符串</param>
        /// <returns></returns>
        public static string MD5Encrypt16(string source)
        {
            var md5 = new MD5CryptoServiceProvider();
            string cipherText =
            BitConverter.ToString(md5.ComputeHash(Encoding.Default.GetBytes(source)), 4, 8);
            cipherText = cipherText.Replace("-", "");
            return cipherText;
        }

        /// <summary>
        /// DES加密
        /// </summary>
        /// <param name="text">需要加密的值</param>
        /// <returns>加密后的结果</returns>
        public static string Encrypt(string text)
        {
            DESCryptoServiceProvider dsp = new DESCryptoServiceProvider();
            using (MemoryStream memStream = new MemoryStream())
            {
                CryptoStream crypStream = new CryptoStream(memStream, dsp.CreateEncryptor(_rgbKey, _rgbIV), CryptoStreamMode.Write);
                StreamWriter sWriter = new StreamWriter(crypStream);
                sWriter.Write(text);
                sWriter.Flush();
                crypStream.FlushFinalBlock();
                memStream.Flush();
                return Convert.ToBase64String(memStream.GetBuffer(), 0, (int)memStream.Length);
            }
        }


        /// <summary>
        /// DES解密
        /// </summary>
        /// <param name="encryptText"></param>
        /// <returns>解密后的结果</returns>
        public static string Decrypt(string encryptText)
        {
            DESCryptoServiceProvider dsp = new DESCryptoServiceProvider();
            byte[] buffer = Convert.FromBase64String(encryptText);

            using (MemoryStream memStream = new MemoryStream())
            {
                CryptoStream crypStream = new CryptoStream(memStream, dsp.CreateDecryptor(_rgbKey, _rgbIV), CryptoStreamMode.Write);
                crypStream.Write(buffer, 0, buffer.Length);
                crypStream.FlushFinalBlock();
                return ASCIIEncoding.UTF8.GetString(memStream.ToArray());
            }
        }

    }

    /// <summary>
    /// 日志类型
    /// </summary>
    public enum LogFile
    {
        Trace,
        Warning,
        Error,
        SQL
    }

}
