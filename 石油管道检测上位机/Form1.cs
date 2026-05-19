using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.AxHost;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock;
using FFTWSharp;
using clsProductionMessage;
using System.Web;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net;
using System.Threading;
using ThreadState = System.Threading.ThreadState;
using 腐蚀检测上位机;
using System.Runtime.CompilerServices;

namespace 石油管道检测上位机
{
    public partial class Form1 : Form
    {
        private System.Timers.Timer timDataReceivedDelay;
        private string strReceived2;
        private Int32 txtcount = 0;
        private string strJiexi="";
        double[] Point_YuanTu = new double[5];
        double[] Point_FFT = new double[5];

  
        public Form1()
        {
            InitializeComponent();
            timDataReceivedDelay = new System.Timers.Timer();
            timDataReceivedDelay.Elapsed += new System.Timers.ElapsedEventHandler(timDataReceivedDelay_Tick);
            GetComList();

        }

        // 计算角度
        double calculateHeading(int x, int y, int z)
        {
            double MagnetcDeclination = 10.47f; //所在地磁偏角，根据情况百度 
            double headingDegrees;

            //if ((x & 0xf000) == 0xf000)
            //    x = x - 65535 + 1;
            //if ((y & 0xf000) == 0xf000)
            //    y = y - 65535 + 1;
            //if ((z & 0xf000) == 0xf000)
            //    z = z - 65535 + 1;

            //float headingRadians = atan2((double)((*y)-offsetY),(double)((*x)-offsetX));  
            double headingRadians = Math.Atan2((double)((y)), (double)((x)));
            // 保证数据在0-2*PI之间  
            if (headingRadians < 0)
                headingRadians += 2 * 3.14159;
            //headingRadians += 2 * Math.Acos(-1);
            headingDegrees = (headingRadians * 180 / 3.14159);
            headingDegrees = headingDegrees + MagnetcDeclination; //磁偏角  
            // <span style="font-family: Arial, Helvetica, sans-serif;">保证数据在0-360之间</span>  
            if (headingDegrees > 360)
                headingDegrees -= 360;
            if (x == 65535 && y == 65535 && z == 65535)
                headingDegrees = 0;
            if (x == 0 && y == 0 && z == 0)
                headingDegrees = 0;
            return headingDegrees;
        }

        //接收延时
        private void timDataReceivedDelay_Tick(object sender, EventArgs e)
        {
            string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            try
            {
              
                timDataReceivedDelay.Stop();

                this.Invoke(new MethodInvoker(delegate
                {
                    this.rtxtMsg.Text = time + "<<< REV:" + strReceived2.Length.ToString() + "\r\n" + this.rtxtMsg.Text + "\r\n";

                }));

                LogManager.Info(strReceived2 + "\r\n");
                System.Diagnostics.Trace.WriteLine(strReceived2 + "\r\n");

                string NodeID = "";
                strReceived2 = strReceived2.ToUpper();
                if (strReceived2.IndexOf("FF FF FF") > -1)
                {
                    List<string> nodes = StringSplit(strReceived2);
                    for (int i = 0; i < nodes.Count; i++)
                    {

                        string parsing = "收<- " + Messageparsing(nodes[i], out NodeID);
                        Access.T_commLog(time, parsing, nodes[i], NodeID);
                    }
                }
                else if (strReceived2.Length > 0)
                    Access.T_commLog(time, "", "收<- " + strReceived2, NodeID);

            }
            catch (Exception ex)
            {
                Access.T_commLog(time, "", strReceived2, "");
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
            strReceived2 = "";
        }


        private List<string> StringSplit(string str)
        {
            List<string> list = new List<string>();
            try
            {
                
                str = str.Replace(" ", "");        //先驱动空格和回车
                str = str.Replace("\n", "");
                str = str.ToUpper();


                bool blWhile = true;
                while (blWhile == true)
                {
                    string strtemp = "";
                    int index = 0;
                    index = str.IndexOf("FFFFFF");

                    strtemp = str.Substring(index + 6, str.Length - 6);  //头

                    index = strtemp.IndexOf("FFFFFF");
                    if (index < strtemp.Length - 6)
                        str = strtemp.Substring(index + 6, strtemp.Length - strtemp.Substring(0, index).Length - 6);
                    else
                        blWhile = false;

                    strtemp = strtemp.Substring(0, index);           //尾
                    if (strtemp.Length % 2 > 0)
                        strtemp += "F";

                        list.Add("FFFFFF" + strtemp + "FFFFFF");
                   
                    if (str.Length < 6)
                        blWhile = false;
                }


            }
            catch (Exception ex)
            {
               
            }
            return list;
        }
            /// <summary>
            /// 解析字符串
            /// </summary>
            /// <param name="str"></param>
            /// <returns></returns>
            private List<string> StringSplit1(string str)
        {
            List<string> list = new List<string>();
            try
            {
                str = str.Replace(" ", "");        //先驱动空格和回车
                str = str.Replace("\n", "");
                int len = str.Length;
                int index = 0;
                int i = 0;
                bool blWhile = true;
                while (blWhile == true)
                {
                    string strArray = "";
                    int end = 0;
                    string temp = "";
                    if (str.Substring(0, 6) == "FFFFFF")
                    {
                       // str.IndexOfAny
                        for (i = 0; i < len;)
                        {
                            strArray += str.Substring(i, 2);
                            if (end < 3 && i > 10)              //判断FF FF FF结尾
                            {
                                if (str.Substring(i, 2) == "FF")
                                {
                                    if (end > 0 && temp != "FF")
                                        end = 0;
                                    else
                                        end++;
                                }
                                temp = str.Substring(i, 2);
                            }

                            i += 2;
                            if (end == 3)
                            {
                                list.Add(strArray);
                                index = i;
                                break;
                            }
                        }
                    }
                    if (index < len)
                    {
                        str = str.Substring(index, len - index);
                        len = len - index;
                    }
                    else
                        blWhile = false;

                }
            }
            catch (Exception ex)
            {
                list.Add (str);
            }
            return list;
        }
        /// <summary>
        ///报文解析
        /// </summary>
        /// <param name="str"></param>
        /// <param name="NodeID"></param>
        /// <returns></returns>
        private string Messageparsing(string str,out string NodeID) {
            string strRen = "";
            NodeID = "";
            string strErrflag = "";
            byte[] Buffer = new byte[3000];
            try
            {               
               
                int bufindex = 0;
                string hexString;
                int number = 0;
                float t;
                string time;
                string sensortype;
                string sensorID;
                str = str.Replace(" ", "");
                str = str.Replace("\n", "");
                bool chkcrc = true;
                int strlen = str.Length ;
              
                if (str.Length % 2 > 0 )
                {
                    chkcrc = false;
                    strlen = strlen - 1;
                }
                for (int i = 0; i < strlen;)
                {
                    hexString = str.Substring(i, 2);
                    number = Convert.ToInt32(hexString, 16);          //转换为整数
                    Buffer[bufindex++] = (byte)number;
                    i = i + 2;
                }              
                
                    //判断CRC 
                    byte[] crc16 = new byte[2];
                    crc16 = LogManager.CRCCalc(Buffer, bufindex - 5, 3);
                   if (crc16[0] != Buffer[bufindex - 4] || crc16[1] != Buffer[bufindex - 5])
                    {
                        strRen += "CRC 校验错误";// "CRC 校验错误";
                    }       
                switch (Buffer[22])
                {
                    case 1:
                        strRen += "设备类型:";
                        strRen += Buffer[20].ToString("X2") + ":";
                        switch (Buffer[20])
                        {
                            case 1:                               
                                strRen += "tcp(zigbee)电磁单通道测厚; \r\n";
                                break;
                            case 2:                                
                                strRen += "lora电磁单通道测厚; \r\n";
                                break;
                            case 3:                                
                                strRen += "lora压电 单通道测厚; \r\n";
                                break;
                            case 4:                               
                                strRen += "tcp(zigbee)电磁多通道测厚; \r\n";
                                break;
                            case 5:                               
                                strRen += "lora电磁多通道测厚; \r\n";
                                break;
                            case 6:                               
                                strRen += "lora压电多通道测厚; \r\n";
                                break;
                            case 7:                                
                                strRen += "蓝牙（松动); \r\n";
                                break;
                            case 8:                               
                                strRen += "lora单通道导波杆; \r\n";
                                break;
                            case 9:
                                strRen += "FGPA高速采集卡; \r\n";
                                /*上传到服务器前10个字节分别是 
						    0-1字节  闸门1位置
							2-3字节  第一个包络的起始位置
							4-5字节  第二个起始位置，
							6-7字节  第三个起始位置，
							8-9字节  第四个起始位置，
							后面600(16bites)*4个包络数据，每个包络600(16bites)个数
							共10字节+（600*2）*4 =4810字节  
						*/


                                break;
                        }

                        strRen += "ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";// + Buffer[16].ToString("X2") + Buffer[17].ToString("X2") + Buffer[18].ToString("X2") + Buffer[19].ToString("X2") + "\r\n";
                        NodeID = Buffer[14].ToString("X2") + Buffer[15].ToString("X2");
                       
                        
                        Int32 n = 0;
                        int j = 0;
                        n = (Buffer[31] * 256 + Buffer[32]) / 2;
                        if (n == 0)
                            n = strlen;
                        double[] dout = new double[n * 2];
                        double[] din = new double[n];
                        double[] data = new double[n];

                        GCHandle hdin, hdout;
                        IntPtr fplan;
                        hdin = GCHandle.Alloc(din, GCHandleType.Pinned);
                        hdout = GCHandle.Alloc(dout, GCHandleType.Pinned);
                        fplan = fftw.dft_r2c_1d(n, hdin.AddrOfPinnedObject(), hdout.AddrOfPinnedObject(), fftw_flags.Estimate);
                        //if (checkBox2.Checked==true)
                        strJiexi = "";
                        int start = 44;
                        if (Buffer[21] == 0x01)   //判断软件版本
                        {
                            start = 43;
                        }
                        else if (Buffer[21] == 0x02)
                        {
                            strRen += "版本;02\r\n";
                            start = 44;
                        }
                        else if (Buffer[21] == 0x03)
                        {
                            strRen += "版本;03\r\n";
                            start = 44;
                        }


                        for (int i = start; i < bufindex - 5;)   //去掉波形前边的厚度温度电压唤醒时间
                        {
                            if (Buffer[23] == 0x01)   //腐蚀 16位有符号
                            {
                                short aa = (short)(Buffer[i] * 256 + Buffer[i + 1]);
                                din[j++] = (double)aa;
                                strJiexi += aa.ToString() + "\r\n";
                                i += 2;
                                //if (bufindex > 1000)
                                //{
                                //    if (i > bufindex - 1000)
                                //        break;
                                //}
                            }
                            else if (Buffer[23] == 0x02)   //震动 16位有符号
                            {

                                short aa = (short)(Buffer[i] * 256 + Buffer[i + 1]);
                                din[j++] = (double)aa;
                                strJiexi += aa.ToString() + "\r\n";
                                i += 2;
                            }
                            else if (Buffer[23] == 0X03)//声纹
                            {
                                number = Buffer[i] + Buffer[i + 1] * 256;
                                din[j++] = (double)number;
                                strJiexi += number.ToString() + "\r\n";
                                i += 2;
                            }
                            else
                                i++;                          
                        }

                        Point_YuanTu = din;

                        //fftw.execute(fplan);
                        ////处理数据                         
                        //double[] data = new double[n];
                        //Point_FFT = new double[n]; ;
                        //for (int i = 0; i < n - 1; i++)
                        //{
                        //    data[i] = Math.Sqrt(dout[2 * i] * dout[2 * i] + dout[2 * i + 1] * dout[2 * i + 1]);
                        //    if (i > 1)
                        //        Point_FFT[i - 1] = data[i];
                        //}
                        ////第k个FFT输出元素对应的频率是f_k = k * Fs / N，其中Fs是采样频率，N是FFT的点数，
                        ////k是索引（通常从0开始，但频谱分析时通常关注从1到N/2或N-1的索引，取决于是否考虑负频率和频谱的对称性
                        //fftw.destroy_plan(fplan);


                        double freq = 0;
                        int index = 0;
                        double sum = 0;
                        double ave = 0;
                        int err = 0;

                       

                        //strRen += "01:传感器数据;\r\n";
                        strRen += "传感器类型:";


                        switch (Buffer[23])
                        {
                            case 1: //strRen += "腐蚀\r\n";

                                strRen += "腐蚀;\r\n";
                                strRen += "序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + ";\r\n";
                               

                                int cyclenumber = 0; //(int)(Buffer[35] * 256 + Buffer[36]);
                                if (Buffer[20] == 3 || Buffer[20] == 6)  //压电节点显示周期数据
                                {
                                     cyclenumber =  (int)(Buffer[35] * 256 + Buffer[36]);
                                    strRen += "周期数:" + cyclenumber.ToString();
                                    //0.000 000 02 * 5920 * 1000 /2     压电声速5920
                                    //(周期数据-零偏) * 0.0592   =厚度(mm)
                                    float tt = Convert.ToSingle(textBox4.Text);           //压电声速
                                    int mm = Convert.ToInt16(textBox5.Text);              //零偏
                                    float xx = (float)(0.00000002 * tt * 1000 / 2);       //系数
                                    float thickness = (float)((cyclenumber - mm) * xx / 2);
                                    strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";
                                    short temp = (short)(Buffer[37] * 256 + Buffer[38]);

                                    //判断最高位是否位1
                                    int ggg = temp;
                                    if ((temp & 0x8000) == 0x8000)
                                    {
                                        ggg = ~(temp - 1);   //先减1 取反
                                        ggg &= 0x7ff;      //MAX31855 最大值0x7ff
                                        ggg = 1 - ggg;     //添加负号
                                    }
                                    strRen += "温度:" + ggg.ToString("0.##") + "摄氏度 \r\n";
                                    if (Buffer[40] == 0x02)
                                        strRen += "电量高 2 \r\n";
                                    else
                                        strRen += "电量低 0 \r\n";

                                    if (Buffer[21] == 0x02)//软件版本02 解析唤醒时间
                                    {
                                        temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                        strRen += "唤醒时间:" + temp.ToString() + "分钟\r\n";
                                    }
                                }
                                else                                     //电磁节点计算
                                {
                                    
                                    if (Buffer[21] == 0x02)                                   //02版本
                                    {
                                        cyclenumber = (int)(Buffer[35] * 256 + Buffer[36]);
                                        //80M采样，每两个点的时间间隔是12.5us
                                        strRen += "周期数:" + cyclenumber.ToString();
                                        float tt = Convert.ToSingle(textBox2.Text);           //声速  
                                                                                              //float mm = Convert.ToSingle(textBox6.Text);         //一个周期厚度0.02025
                                                                                              //系数= 声速 * 0.000 000 0125 * 1000 /2 
                                                                                              //系数= 声速 * 0.02025
                                                                                              //周期 * 系数 =厚度mm
                                        float mm = (float)(tt * 0.0000000125 * 1000 / 2);
                                        float thickness = (float)(cyclenumber * mm);

                                        strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";
                                        short temp = (short)(Buffer[37] * 256 + Buffer[38]);
                                        strRen += "温度:" + temp.ToString("0.##") + "摄氏度 \r\n";
                                        if (Buffer[40] == 0x02)
                                            strRen += "电量高 2 \r\n";
                                        else
                                            strRen += "电量低 0 \r\n";
                                        if (Buffer[21] == 0x02)//软件版本02 解析唤醒时间
                                        {
                                            temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                            strRen += "唤醒时间:" + temp.ToString() + "分钟\r\n";
                                        }

                                        //err = (Buffer[29] * 256 + Buffer[30]);
                                        //if (err > 0)
                                        //    strRen += "故障代码:" + err.ToString("X2");

                                    }
                                    else if (Buffer[21] == 0x03)
                                    {
                                        //if (err > 0)
                                        //    strRen += "故障代码:" + err.ToString("X2")+"\r\n";

                                        cyclenumber = (int)(Buffer[35] * 256 + Buffer[36]);
                                        strRen += "周期数:" + cyclenumber.ToString();
                                        float tt = Convert.ToSingle(textBox2.Text);                                                  float mm = (float)(tt * 0.0000000125 * 1000 / 2);
                                        float thickness = (float)(cyclenumber * mm);
                                        strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";

                                        short temp = (short)(Buffer[37] * 256 + Buffer[38]);
                                        strRen += "温度:" + temp.ToString("0.##") + "摄氏度 \r\n";

                                        temp = (short)(Buffer[39] * 256 + Buffer[40]);
                                        strRen += "电量:" + temp.ToString() + " \r\n";

                                        temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                        if(temp==0)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 自动 \r\n";
                                        }
                                        else if(temp==1)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 参数 \r\n";
                                        }

                                        temp = (short)(Buffer[43] * 256 + Buffer[44]);
                                        strRen += "厚度具体来源:" + temp.ToString() + "\r\n";

                                        temp = (short)(Buffer[45] * 256 + Buffer[46]);
                                        strRen += "增益:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[47] * 256 + Buffer[48]);
                                        strRen += "平均数:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[49] * 256 + Buffer[50]);
                                        strRen += "测量范围:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[51] * 256 + Buffer[52]);
                                        strRen += "回波模式:" + temp.ToString() + ";";

                                   
                                        temp = (short)(Buffer[53] * 256 + Buffer[54]);
                                        strRen += "闸门1开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[55] * 256 + Buffer[56]);
                                        strRen += "闸门1结束:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[57] * 256 + Buffer[58]);
                                        strRen += "闸门2开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[59] * 256 + Buffer[60]);
                                        strRen += "闸门2结束:" + temp.ToString() + ";\r\n";

                                        temp = (short)(Buffer[61] * 256 + Buffer[62]);
                                        strRen += "闸门1数据:" + temp.ToString() + "-"; //闸门1中第一波峰位置 
                                        temp = (short)(Buffer[63] * 256 + Buffer[64]);
                                        strRen +=  temp.ToString() + ";";               //闸门1中第一波峰大小

                                        temp = (short)(Buffer[65] * 256 + Buffer[66]);
                                        strRen += temp.ToString() + "-";                //闸门1中第二波峰位置 
                                        temp = (short)(Buffer[67] * 256 + Buffer[68]);
                                        strRen += temp.ToString() + ";";               //闸门1中第二波峰大小

                                        temp = (short)(Buffer[69] * 256 + Buffer[70]);
                                        strRen += temp.ToString() + "-";                //闸门1中第三波峰位置 
                                        temp = (short)(Buffer[71] * 256 + Buffer[72]);
                                        strRen += temp.ToString() + ";\r\n";               //闸门1中第三波峰大小


                                        temp = (short)(Buffer[73] * 256 + Buffer[74]);
                                        strRen += "闸门2数据:" + temp.ToString() + "-"; //闸门2中第一波峰位置 
                                        temp = (short)(Buffer[75] * 256 + Buffer[76]);
                                        strRen += temp.ToString() + ";";               //闸门2中第一波峰大小

                                        temp = (short)(Buffer[77] * 256 + Buffer[78]);
                                        strRen += temp.ToString() + "-";                //闸门2中第二波峰位置 
                                        temp = (short)(Buffer[79] * 256 + Buffer[80]);
                                        strRen += temp.ToString() + ";";               //闸门2中第二波峰大小

                                        temp = (short)(Buffer[81] * 256 + Buffer[82]);
                                        strRen += temp.ToString() + "-";                //闸门2中第三波峰位置 
                                        temp = (short)(Buffer[83] * 256 + Buffer[84]);
                                        strRen += temp.ToString() + ";";               //闸门2中第三波峰大小

                                        err = (Buffer[29] * 256 + Buffer[30]);
                                        

                                    }
                                    else if (Buffer[21] == 0x04)
                                    {
                                        if (err > 0)
                                            strRen += "故障代码:" + err.ToString("X2");

                                        cyclenumber = (int)(Buffer[35] * 256 + Buffer[36]);
                                        strRen += "周期数:" + cyclenumber.ToString();
                                        float tt = Convert.ToSingle(textBox2.Text); float mm = (float)(tt * 0.0000000125 * 1000 / 2);
                                        float thickness = (float)(cyclenumber * mm);
                                        strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";

                                        short temp = (short)(Buffer[37] * 256 + Buffer[38]);
                                        strRen += "温度:" + temp.ToString("0.##") + "摄氏度 \r\n";

                                        temp = (short)(Buffer[39] * 256 + Buffer[40]);
                                        strRen += "电量:" + temp.ToString() + " \r\n";

                                        temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                        if (temp == 0)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 自动 \r\n";
                                        }
                                        else if (temp == 1)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 参数 \r\n";
                                        }

                                        temp = (short)(Buffer[43] * 256 + Buffer[44]);
                                        strRen += "厚度具体来源:" + temp.ToString() + "\r\n";

                                        temp = (short)(Buffer[45] * 256 + Buffer[46]);
                                        strRen += "增益:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[47] * 256 + Buffer[48]);
                                        strRen += "平均数:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[49] * 256 + Buffer[50]);
                                        strRen += "测量范围:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[51] * 256 + Buffer[52]);
                                        strRen += "回波模式:" + temp.ToString() + ";";


                                        temp = (short)(Buffer[53] * 256 + Buffer[54]);
                                        strRen += "闸门1开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[55] * 256 + Buffer[56]);
                                        strRen += "闸门1结束:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[57] * 256 + Buffer[58]);
                                        strRen += "闸门2开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[59] * 256 + Buffer[60]);
                                        strRen += "闸门2结束:" + temp.ToString() + ";\r\n";

                                        temp = (short)(Buffer[61] * 256 + Buffer[62]);
                                        strRen += "闸门1数据:" + temp.ToString() + "-"; //闸门1中第一波峰位置 
                                        temp = (short)(Buffer[63] * 256 + Buffer[64]);
                                        strRen += temp.ToString() + ";";               //闸门1中第一波峰大小

                                        temp = (short)(Buffer[65] * 256 + Buffer[66]);
                                        strRen += temp.ToString() + "-";                //闸门1中第二波峰位置 
                                        temp = (short)(Buffer[67] * 256 + Buffer[68]);
                                        strRen += temp.ToString() + ";";               //闸门1中第二波峰大小

                                        temp = (short)(Buffer[69] * 256 + Buffer[70]);
                                        strRen += temp.ToString() + "-";                //闸门1中第三波峰位置 
                                        temp = (short)(Buffer[71] * 256 + Buffer[72]);
                                        strRen += temp.ToString() + ";\r\n";               //闸门1中第三波峰大小


                                        temp = (short)(Buffer[73] * 256 + Buffer[74]);
                                        strRen += "闸门2数据:" + temp.ToString() + "-"; //闸门2中第一波峰位置 
                                        temp = (short)(Buffer[75] * 256 + Buffer[76]);
                                        strRen += temp.ToString() + ";";               //闸门2中第一波峰大小

                                        temp = (short)(Buffer[77] * 256 + Buffer[78]);
                                        strRen += temp.ToString() + "-";                //闸门2中第二波峰位置 
                                        temp = (short)(Buffer[79] * 256 + Buffer[80]);
                                        strRen += temp.ToString() + ";";               //闸门2中第二波峰大小

                                        temp = (short)(Buffer[81] * 256 + Buffer[82]);
                                        strRen += temp.ToString() + "-";                //闸门2中第三波峰位置 
                                        temp = (short)(Buffer[83] * 256 + Buffer[84]);
                                        strRen += temp.ToString() + ";\r\n";               //闸门2中第三波峰大小

                                        err = (Buffer[29] * 256 + Buffer[30]);
                                        strRen += "唤醒时间:" + (Buffer[bufindex - 7] * 256 + Buffer[bufindex - 6]).ToString() + "分钟;";



                                    }
                                    else if (Buffer[21] == 0x05)
                                    {
                                        err = (Buffer[29] * 256 + Buffer[30]);
                                        if (err > 0)
                                            strRen += "故障代码:" + err.ToString("X4")+"\r\n";
                                        
                                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") +" " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";

                                        cyclenumber = (int)(Buffer[35] * 256 + Buffer[36]);
                                        strRen += "周期数:" + cyclenumber.ToString();
                                        float tt = Convert.ToSingle(textBox2.Text); float mm = (float)(tt * 0.0000000125 * 1000 / 2);
                                        float thickness = (float)(cyclenumber * mm);
                                        strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";

                                        short temp = (short)(Buffer[37] * 256 + Buffer[38]);
                                        strRen += "温度:" + temp.ToString("0.##") + "摄氏度 \r\n";

                                        temp = (short)(Buffer[39] * 256 + Buffer[40]);
                                        strRen += "电量:" + temp.ToString() + " \r\n";

                                        temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                        if (temp == 0)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 自动 \r\n";
                                        }
                                        else if (temp == 1)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 参数 \r\n";
                                        }

                                        temp = (short)(Buffer[43] * 256 + Buffer[44]);
                                        strRen += "厚度具体来源:" + temp.ToString() + "\r\n";

                                        temp = (short)(Buffer[45] * 256 + Buffer[46]);
                                        strRen += "增益:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[47] * 256 + Buffer[48]);
                                        strRen += "平均数:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[49] * 256 + Buffer[50]);
                                        strRen += "测量范围:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[51] * 256 + Buffer[52]);
                                        strRen += "回波模式:" + temp.ToString() + ";";


                                        temp = (short)(Buffer[53] * 256 + Buffer[54]);
                                        strRen += "闸门1开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[55] * 256 + Buffer[56]);
                                        strRen += "闸门1结束:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[57] * 256 + Buffer[58]);
                                        strRen += "闸门2开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[59] * 256 + Buffer[60]);
                                        strRen += "闸门2结束:" + temp.ToString() + ";\r\n";
                                        //Buffer[bufindex - 4] || crc16[1] != Buffer[bufindex - 5]
                                        strRen += "唤醒时间:" + (Buffer[bufindex-7] * 256 + Buffer[bufindex-6]).ToString() + "分钟;";

                                    }
                                    else if (Buffer[21] == 0x06)
                                    {
                                        err = (Buffer[29] * 256 + Buffer[30]);
                                        if (err > 0)
                                            strRen += "故障代码:" + err.ToString("X4") + "\r\n";

                                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") + " " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";

                                        cyclenumber = (int)(Buffer[35] * 256 + Buffer[36]);
                                        strRen += "周期数:" + cyclenumber.ToString();
                                        float tt = Convert.ToSingle(textBox2.Text); float mm = (float)(tt * 0.0000000125 * 1000 / 2);
                                        float thickness = (float)(cyclenumber * mm);
                                        strRen += "厚度:" + thickness.ToString("0.##") + "mm\r\n";

                                        short temp = (short)(Buffer[37] * 256 + Buffer[38]);
                                        strRen += "温度:" + temp.ToString("0.##") + "摄氏度 \r\n";

                                        temp = (short)(Buffer[39] * 256 + Buffer[40]);
                                        strRen += "电量:" + temp.ToString() + " \r\n";

                                        temp = (short)(Buffer[41] * 256 + Buffer[42]);
                                        if (temp == 0)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 自动 \r\n";
                                        }
                                        else if (temp == 1)
                                        {
                                            strRen += "算法:" + temp.ToString() + " 参数 \r\n";
                                        }

                                        temp = (short)(Buffer[43] * 256 + Buffer[44]);
                                        strRen += "厚度具体来源:" + temp.ToString() + "\r\n";

                                        temp = (short)(Buffer[45] * 256 + Buffer[46]);
                                        strRen += "增益:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[47] * 256 + Buffer[48]);
                                        strRen += "平均数:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[49] * 256 + Buffer[50]);
                                        strRen += "测量范围:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[51] * 256 + Buffer[52]);
                                        strRen += "回波模式:" + temp.ToString() + ";";


                                        temp = (short)(Buffer[53] * 256 + Buffer[54]);
                                        strRen += "闸门1开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[55] * 256 + Buffer[56]);
                                        strRen += "闸门1结束:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[57] * 256 + Buffer[58]);
                                        strRen += "闸门2开始:" + temp.ToString() + ";";

                                        temp = (short)(Buffer[59] * 256 + Buffer[60]);
                                        strRen += "闸门2结束:" + temp.ToString() + ";\r\n";
                                        //Buffer[bufindex - 4] || crc16[1] != Buffer[bufindex - 5]
                                        strRen += "唤醒时间:" + (Buffer[bufindex - 7] * 256 + Buffer[bufindex - 6]).ToString() + "分钟;";


                                        err = (Buffer[29] * 256 + Buffer[30]);


                                    }

                                }
                                break;
                            case 2: // strRen += "震动\r\n";
                                    //找到最大值，计算出加速度


                                fftw.execute(fplan);
                                //处理数据                         
                                data = new double[n];
                                Point_FFT = new double[n]; ;
                                for (int i = 0; i < n - 1; i++)
                                {
                                    data[i] = Math.Sqrt(dout[2 * i] * dout[2 * i] + dout[2 * i + 1] * dout[2 * i + 1]);
                                    if (i > 1)
                                        Point_FFT[i - 1] = data[i];
                                }
                                //第k个FFT输出元素对应的频率是f_k = k * Fs / N，其中Fs是采样频率，N是FFT的点数，
                                //k是索引（通常从0开始，但频谱分析时通常关注从1到N/2或N-1的索引，取决于是否考虑负频率和频谱的对称性
                                fftw.destroy_plan(fplan);

                                strRen += "震动;\r\n";
                                int num = (int)(Buffer[25]);
                                if (num == 1)
                                    strRen += "序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + " X轴;\r\n";
                                if (num == 2)
                                    strRen += "序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + " Y轴;\r\n";
                                if (num == 3)
                                    strRen += "序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + " Z轴;\r\n";

                                err = (Buffer[29] * 256 + Buffer[30]);
                                if (err > 0)
                                    strRen += "故障代码:" + err.ToString("X2");

                                double max345 = 0;
                                double min345 = 0;
                                freq = 0;
                                index = 0;
                                sum = 0;
                                for (int i = 1; i < n - 1; i++)
                                {
                                    if (din[i] < min345)
                                        min345 = din[i];

                                    if (max345 < Math.Abs(din[i]))
                                        max345 = din[i];
                                    if (freq < data[i] && data[i] > 500)
                                    {
                                        freq = data[i];
                                        index = i;
                                    }
                                    sum += data[i];
                                }
                                double acce = max345 / 32 / 10;
                                freq = (float)((float)(index * 0.8) / (float)n * 1000);
                                strRen += "加速度:" + acce.ToString("0.##") + "g\r\n";
                                strRen += "频率:" + freq.ToString("0.##") + "HZ\r\n";

                                ave = sum / (n - 1);

                                for (int i = 1; i < n - 1; i++)
                                {
                                    if (data[i] > ave * 6)
                                    {
                                        freq = (float)((float)(i * 0.8) / (float)n * 1000);
                                        strRen += "频率:" + freq.ToString("0.##") + "HZ\r\n";
                                    }
                                }

                                break;
                            case 3: //strRen += "声纹\r\n";
                                strRen += "声纹;\r\n";
                                strRen += "序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + ";\r\n";

                                fftw.execute(fplan);
                                //处理数据                         
                                data = new double[n];
                                Point_FFT = new double[n]; ;
                                for (int i = 0; i < n - 1; i++)
                                {
                                    data[i] = Math.Sqrt(dout[2 * i] * dout[2 * i] + dout[2 * i + 1] * dout[2 * i + 1]);
                                    if (i > 1)
                                        Point_FFT[i - 1] = data[i];
                                }
                                //第k个FFT输出元素对应的频率是f_k = k * Fs / N，其中Fs是采样频率，N是FFT的点数，
                                //k是索引（通常从0开始，但频谱分析时通常关注从1到N/2或N-1的索引，取决于是否考虑负频率和频谱的对称性
                                fftw.destroy_plan(fplan);

                                freq = 0;
                                index = 0;
                                sum = 0;
                                for (int i = 1; i < n - 1; i++)
                                {
                                    sum += data[i];
                                }
                                ave = sum / (n - 1);
                                for (int i = 1; i < n - 1; i++)
                                {
                                    if (data[i] > ave * 10)
                                    {
                                        freq = (float)((float)(i * 100) / (float)(n / 2));
                                        strRen += "频率:" + freq.ToString("0.##") + "kHZ\r\n";
                                        strRen += "幅值:" + data[i].ToString("0.##") + "\r\n";
                                    }
                                }

                                //找到超过阈值的周期数
                                //for (int i = 1; i < n - 1; i++)
                                //{
                                //    if (data[i] > 3000)
                                //    {
                                //        //计算I的频率
                                //        //freq = (float)((float)(i * 100) / (float)(n / 2));
                                //        freq = (float)((float)(i * 100) / (float)(n));
                                //        strRen += "频率:" + freq.ToString("0.##") + "kHZ\r\n";
                                //        strRen += "幅值:" + data[i].ToString("0.##") + "\r\n";
                                //    }
                                //}
                                break;
                            case 4:  // strRen += "松动\r\n";
                                strRen += "松动;\r\n";
                                break;
                        }

                        err = (Buffer[29] * 256 + Buffer[30]);
                        if (err > 0)
                            strRen += "故障代码:" + err.ToString("X4") + "\r\n";
                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") + " " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";

                        hdin.Free();
                        hdout.Free();

                        break;
                    case 0xee:
                      

                        if (bufindex == 40)
                        {
                            strRen = "主节点回复上位机";
                            strRen = strRen + ";" + "设置主节点轮训列表";

                          

                            if (Buffer[34] == 0xee)
                            {
                                strRen = strRen + ";" + "成功";
                            }
                            else
                            {
                                strRen = strRen + ";" + "失败";
                            }
                        }
                        else
                        {
                            strRen += "EE:设置主节点轮训列表;\r\n";

                           
                            for (int i = 33; i < 212;)
                            {
                                if (Buffer[i] != 0)
                                {
                                    strRen += "类型:" + Buffer[i].ToString() + ",";
                                    strRen += "ID:" + Buffer[i + 1].ToString("X2") + Buffer[i + 2].ToString("X2") + ";";
                                }
                                i += 3;
                            }
                        }
                        err = (Buffer[29] * 256 + Buffer[30]);
                        if (err > 0)
                            strRen += "故障代码:" + err.ToString("X4") + "\r\n";
                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") + " " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";

                        break;
                    case 0xed:
                        if (bufindex == 40)
                        {
                            strRen = "主节点回复上位机";
                            strRen = strRen + ";" + "设置子节点测厚参数";
                            if (Buffer[34] == 0xee)
                            {
                                strRen = strRen + ";" + "成功";
                            }
                            else
                            {
                                strRen = strRen + ";" + "失败";
                            }
                        }
                        else
                        {
                            strRen += "ED:设置子节点;\r\n";
                            strRen += "ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";// + Buffer[16].ToString("X2") + Buffer[17].ToString("X2") + Buffer[18].ToString("X2") + Buffer[19].ToString("X2") + "\r\n";
                            NodeID = Buffer[14].ToString("X2") + Buffer[15].ToString("X2");
                            strRen += "唤醒时间:" + (Buffer[33] * 256 + Buffer[34]).ToString() + "分钟;";
                            strRen += "传感器上传间隔:" + (Buffer[35] * 256 + Buffer[36]).ToString() + "分钟;";
                            if (Buffer[128] == 0x03)
                                strRen += "03:调试模式";
                            else
                                strRen += "生产模式";

                        }
                        err = (Buffer[29] * 256 + Buffer[30]); 
                        if (err > 0)
                            strRen += "故障代码:" + err.ToString("X4") + "\r\n";
                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") + " " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";


                        break;
                    case 0xec:
                       
                        if (bufindex == 40)
                        {
                            strRen += "主节点回复上位机";
                            strRen += ";" + "设置传感器";                          

                            if (Buffer[34] == 0xee)
                            {
                                strRen += ";" + "成功";
                            }
                            else
                            {
                                strRen += ";" + "失败";
                            }
                        }
                        else
                        {
                            strRen += "EC:设置传感器;\r\n";
                            strRen += "ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";// + Buffer[16].ToString("X2") + Buffer[17].ToString("X2") + Buffer[18].ToString("X2") + Buffer[19].ToString("X2") + "\r\n";
                            NodeID = Buffer[14].ToString("X2") + Buffer[15].ToString("X2");

                            strRen += "传感器序号:" + Buffer[24].ToString("X2") + Buffer[25].ToString("X2") + ";\r\n";

                          

                            number = (int)(Buffer[33] << 8) + (int)Buffer[34];
                            strRen = strRen + ";" + "平均等级:" + number.ToString();

                            number = (int)(Buffer[35] << 8) + (int)Buffer[36];
                            strRen = strRen + ";" + "最大厚度:" + number.ToString();

                            number = (int)(Buffer[37] << 8) + (int)Buffer[38];
                            strRen = strRen + ";" + "始波宽度:" + number.ToString();

                            number = (int)(Buffer[39] << 8) + (int)Buffer[40];
                            strRen = strRen + ";" + "增益:" + number.ToString();

                            number = (int)(Buffer[41] << 8) + (int)Buffer[42];
                            strRen = strRen + ";" + "波高:" + number.ToString();

                            number = (int)(Buffer[43] << 8) + (int)Buffer[44];
                            strRen = strRen + ";" + "闸门一开始:" + number.ToString();

                            number = (int)(Buffer[45] << 8) + (int)Buffer[46];
                            strRen = strRen + ";" + "闸门一截止:" + number.ToString();

                            number = (int)(Buffer[47] << 8) + (int)Buffer[48];
                            strRen = strRen + ";" + "闸门二开始:" + number.ToString();

                            number = (int)(Buffer[49] << 8) + (int)Buffer[50];
                            strRen = strRen + ";" + "闸门二截止:" + number.ToString();

                            number = (int)(Buffer[51] << 8) + (int)Buffer[52];
                            strRen = strRen + ";" + "单双波:" + number.ToString();

                            number = (int)(Buffer[53] << 8) + (int)Buffer[54];
                            strRen = strRen + ";" + "起始位:" + number.ToString();

                            number = (int)(Buffer[55] << 8) + (int)Buffer[56];
                            strRen = strRen + ";" + "声速:" + number.ToString();

                            number = (int)(Buffer[57] << 8) + (int)Buffer[58];
                            strRen = strRen + ";" + "工作模式:" + number.ToString();
                        }
                        err = (Buffer[29] * 256 + Buffer[30]);
                        if (err > 0)
                            strRen += "故障代码:" + err.ToString("X4") + "\r\n";
                        strRen += "数据长度:0x" + ((Buffer[31] * 256 + Buffer[32])).ToString("X4") + " " + ((int)(Buffer[31] * 256 + Buffer[32])).ToString() + "\r\n";

                        break;
                    case 0xae:
                        strRen += "AE:获取主节点信息，子节点列表,\r\n";
                        strRen += "主节点ID:" + Buffer[8].ToString("X2") + Buffer[9].ToString("X2") + ";\r\n";
                        strRen += " 子节点列表: ";
                        for (int i = 0; i < 60; i++)
                        {
                            if (Buffer[i * 3 + 34] > 0 || Buffer[i * 3 + 35] > 0)
                            {
                                strRen += "类型:" + Buffer[i * 3 + 33].ToString("X2") + ",";
                                strRen += "ID:" + Buffer[i * 3 + 34].ToString("X2") + Buffer[i * 3 + 35].ToString("X2") + ";";
                            }
                        }
                        break;
                    case 0xad:
                        strRen += "AD:获取子节点信息，\r\n";
                        strRen += "主节点ID:" + Buffer[8].ToString("X2") + Buffer[9].ToString("X2") + ";子节点ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";
                        int uptime = (int)(Buffer[33] * 256 + Buffer[34]);
                        strRen += "子节点唤醒时间: " + uptime.ToString() + "分钟\r\n";
                        uptime = (int)(Buffer[35] * 256 + Buffer[36]);                     
                        strRen += "传感器上传间隔: " + uptime.ToString() + "分钟;\r\n";

                        if (Buffer[128] == 0x03)
                            strRen += ";03:调试模式";
                        else
                            strRen += ";生产模式";

                        strRen += " 传感器: ";

                        for (int i = 0; i < 30; i++)
                        {
                            if (Buffer[i * 3 + 38] > 0 || Buffer[i * 3 + 39] > 0)
                            {
                                strRen += "类型:" + Buffer[i * 3 + 37].ToString("X2") + ",";
                                strRen += "ID:" + Buffer[i * 3 + 38].ToString("X2") + Buffer[i * 3 + 39].ToString("X2") + ";";
                            }
                        }
                        break;
                    case 0xAF:
                        strRen += "AF:获取子节点信息，\r\n";
                        strRen += "主节点ID:" + Buffer[8].ToString("X2") + Buffer[9].ToString("X2") + ";子节点ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";
                        int uptime1 = (int)(Buffer[33] * 256 + Buffer[34]);
                        strRen += "子节点唤醒时间: " + uptime1.ToString() + "分钟;\r\n";
                        uptime1 = (int)(Buffer[35] * 256 + Buffer[36]);
                        strRen += "传感器上传间隔: " + uptime1.ToString() + "分钟;\r\n";

                        uptime1 = (int)(Buffer[127] * 256 + Buffer[128]);
                        strRen += "子节点上传次数: " + uptime1.ToString() + "\r\n";
                        break;
                    case 0xac:
                        strRen += "AC:获取传感器信息，\r\n";
                        strRen += "主节点ID:" + Buffer[8].ToString("X2") + Buffer[9].ToString("X2") + ";子节点ID:" + Buffer[14].ToString("X2") + Buffer[15].ToString("X2") + ";\r\n";
                        strRen += "传感器类型: " + Buffer[26].ToString("X2") + "传感器ID: " + Buffer[27].ToString("X2") + Buffer[28].ToString("X2") + "\r\n";
                        strRen += " 测厚参数：";
                        int ttt = 0;
                        ttt = (int)(Buffer[33] * 256 + Buffer[34]);
                        strRen += "平均等级:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[35] * 256 + Buffer[36]);
                        strRen += "最大厚度:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[37] * 256 + Buffer[38]);
                        strRen += " 始波宽度:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[39] * 256 + Buffer[40]);
                        strRen += " 增益:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[41] * 256 + Buffer[42]);
                        strRen += " 波高:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[43] * 256 + Buffer[44]);
                        strRen += " 闸门一开始:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[45] * 256 + Buffer[46]);
                        strRen += " 闸门一截止:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[47] * 256 + Buffer[48]);
                        strRen += " 闸门二开始:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[49] * 256 + Buffer[50]);
                        strRen += " 闸门二截止:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[51] * 256 + Buffer[52]);
                        strRen += " 单双波:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[53] * 256 + Buffer[54]);
                        strRen += " 起始位:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[55] * 256 + Buffer[56]);
                        strRen += " 声速:" + ttt.ToString() + ";";

                        ttt = (int)(Buffer[57] * 256 + Buffer[58]);
                        strRen += " lora工作模式:" + ttt.ToString() + ";";
                        break;
                }
                       
                return strRen;
            }
            catch (Exception ex)
            {
                strRen = "报文格式错误 " ;
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
                return strRen; 
           }
        }
      
        private void InputNumber(KeyPressEventArgs e, System.Windows.Forms.TextBox textbox)
        {
            ////如果输入的不是数字键，也不是回车键、Backspace键，则取消该输入
            //if (!(Char.IsNumber(e.KeyChar)) && e.KeyChar != (char)13 && e.KeyChar != (char)8)
            //{
            //    e.Handled = true;
            //}

            if (((int)e.KeyChar < 48 || (int)e.KeyChar > 57) && (int)e.KeyChar != 8 && (int)e.KeyChar != 46)

                e.Handled = true;

            //小数点的处理。

            if ((int)e.KeyChar == 46)                           //小数点

            {

                if (textbox.Text.Length <= 0)

                    e.Handled = true;   //小数点不能在第一位

                else

                {

                    float f;
                    float oldf;
                    bool b1 = false, b2 = false;
                    b1 = float.TryParse(textbox.Text, out oldf);

                    b2 = float.TryParse(textbox.Text + e.KeyChar.ToString(), out f);

                    if (b2 == false)

                    {

                        if (b1 == true)

                            e.Handled = true;

                        else

                            e.Handled = false;

                    }

                }

            }

        }

        private Boolean VerifyText(System.Windows.Forms.TextBox txt)
        {
            if (txt.Text.Length == 0)
            {
                MessageBox.Show("输入不能为空！", "提示");
                txt.Focus(); 
                return false;
            }
            return true;
        }
       
        private void GetComList()
        {//using System.Management; //手动引用 System.Management.dll
            try
            {
                comboBox2.Items.Clear();
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("select * from Win32_PnPEntity"))
                {
                    var hardInfos = searcher.Get();
                    int index = 1;
                    foreach (var hardInfo in hardInfos)
                    {
                        if (hardInfo.Properties["Name"].Value != null && hardInfo.Properties["Name"].Value.ToString().Contains("(COM"))
                        {
                            String strComName = hardInfo.Properties["Name"].Value.ToString();
                            comboBox2.Items.Add(index + ":" + strComName);
                            index += 1;
                        }
                    }
                    //comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
                    comboBox2.SelectedIndex = 0;
                }
            }
            catch
            {

            }
        }

        private void GetIP()
        {
            NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();    //获取说有网卡信息
            foreach (NetworkInterface adapter in nics)
            {
                //Wireless80211--无线网卡    Ppp--宽带连接    Ethernet--以太网卡 
                if (adapter.NetworkInterfaceType == NetworkInterfaceType.Ethernet && adapter.Description != "Bluetooth Device (Personal Area Network)")  //判断是否为以太网卡
                {
                    IPInterfaceProperties ip = adapter.GetIPProperties();    //获取以太网卡网络接口信息
                    UnicastIPAddressInformationCollection ipCollection = ip.UnicastAddresses;  //获取单播地址集
                    foreach (UnicastIPAddressInformation ipadd in ipCollection)
                    {
                        //InterNetwork--IPV4地址    InterNetworkV6--IPV6地址   Max--MAX 位址
                        if (ipadd.Address.AddressFamily == AddressFamily.InterNetwork) //判断是否为ipv4 
                            comboBox_IP.Items.Add(ipadd.Address.ToString());//获取ip
                    }
                }
            }


            //string hostName = Dns.GetHostName();//本机名   
            //System.Net.IPAddress[] addressList = Dns.GetHostAddresses("");//会返回所有地址，包括IPv4和IPv6   
            //foreach (IPAddress ip in addressList)
            //{
            //    if (ip.AddressFamily == AddressFamily.InterNetwork)
            //    comboBox_IP.Items.Add(ip.ToString());
            //}
        }


        private void cmdOpenserialPort_Click(object sender, EventArgs e)
        {
            if (serialPort1.IsOpen == false)
            {
                string strCom = comboBox2.Text;
                int index = strCom.IndexOf("COM");
                strCom = strCom.Substring(index, strCom.Length - index);
                index = strCom.IndexOf(")");
                strCom = strCom.Substring(0, index);
                serialPort1.PortName = strCom;
            }
            if (cmdOpenserialPort.Text == "打开串口" && serialPort1.IsOpen == false)
            {
                serialPort1.Open();
                cmdOpenserialPort.Text = "关闭串口";
            }
            else
            {
                serialPort1.Close();
                cmdOpenserialPort.Text = "打开串口";
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

            //string hexString = "AB"; // 输入的十六进制字符串
            //int number = Convert.ToInt32(hexString, 16); // 转换为整数
            //string formattedHex = "0x" + hexString.ToLower(); // 格式化为0xab形式
            //Console.WriteLine(formattedHex); // 输出结果          

            CheckForIllegalCrossThreadCalls = false;
            this.Text = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name + "V1.0";
            GetIP();

            string path = System.Environment.CurrentDirectory;
            string DataBaseConn = @"Provider=Microsoft.ACE.OLEDB.12.0; Data Source=";
            // Debug.Print(path);
            DataBaseConn = DataBaseConn + path + "\\Database1.mdb"; //数据库密码
            Access.connectionString = DataBaseConn;
            
            string sql = "select MasterID,NodeID,NodeType,TypeID,WakeUpTime,sensorUpdatatime,version,workmode " +
                " FROM  T_Master ";
            DataTable DT = Access.Get(sql);
            for (int i = 0; i < DT.Rows.Count; i++)
            {
                ListViewItem lvi = new ListViewItem();
                lvi.Text = DT.Rows[i]["MasterID"].ToString();
                lvi.SubItems.Add(DT.Rows[i]["NodeID"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["NodeType"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["WakeUpTime"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["sensorUpdatatime"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["version"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["workmode"].ToString());
                this.lstMaster.Items.Add(lvi);
            }

            this.dateTimePicker1.Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,0,0,0);
            this.dateTimePicker2.Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 59, 0);

            sql = "select thickness,min1,max1,wavewidth,gain,adcvalue, gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC " +
                " FROM  t_standard ";
            DataTable DTst = Access.Get(sql);
            for (int i = 0; i < DTst.Rows.Count; i++)
            {
                ListViewItem lvi = new ListViewItem();
                lvi.Text = DTst.Rows[i]["thickness"].ToString();
                lvi.SubItems.Add(DTst.Rows[i]["min1"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["max1"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["wavewidth"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["gain"].ToString());

                lvi.SubItems.Add(DTst.Rows[i]["adcvalue"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["gata1beign"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["gate1end"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["gate2begin"].ToString());

                lvi.SubItems.Add(DTst.Rows[i]["gate2end"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["EEorE"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["waveshowbegin"].ToString());
                lvi.SubItems.Add(DTst.Rows[i]["VEC"].ToString());
                this.lstStandard.Items.Add(lvi);
                cboStandard.Items.Add(lvi.Text);
            }


                MessageBox.Show("请打开串口", "提示");
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void txtWakeUpTime_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtNodeID_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtNodeID);
        }

        private void txtNodeID_Leave(object sender, EventArgs e)
        {
            VerifyText(txtNodeID);
        }

        private void txtWakeUpTime_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtWakeUpTime);
        }

        private void txtmin_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtmin);
        }

        private void txtmax_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtmax);
        }

        private void txtwavewidth_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtwavewidth);
        }

        private void txtgain_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtgain);
        }

        private void txtadcvalue_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtadcvalue);
        }
                
        private void txtgata1beign_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtgata1beign);
        }

        private void txtgate1end_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtgate1end);
        }

        private void txtgate2begin_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtgate2begin);
        }

        private void txtgate2end_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtgate2end);
        }

        private void txteeore_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtEEorE);
        }

        private void txtwaveshowbegin_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtwaveshowbegin);
        }

        private void txtVEC_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtVEC);
        }

        private void lstHostPllList_MouseClick(object sender, MouseEventArgs e)
        {
            System.Windows.Forms.ListView listView = (System.Windows.Forms.ListView)sender;
            ListViewItem item = listView.GetItemAt(e.X, e.Y);

            //if (item != null && e.Button == MouseButtons.Right)
            //{
            //    //cmsListViewItem是我们添加的菜单控件
            //    this.cmsLstItem.Show(listView, e.X, e.Y);
            //    listViewSelect = this.lstY9;
            //}
            //cboworkmode.Items.Clear();
            //cboworkmode.Items.Add("唤醒");
            //cboworkmode.Items.Add("常电");

            try
            {
                int itemsindex = 1;

                txtNodeID.Text = item.Text;
                cbosensorType.Text = item.SubItems[itemsindex++].Text;
                txtSersorID.Text = item.SubItems[itemsindex++].Text;                        
                txtmin.Text=item.SubItems[itemsindex++].Text;
                txtmax.Text = item.SubItems[itemsindex++].Text;
                txtwavewidth.Text = item.SubItems[itemsindex++].Text;
                txtgain.Text = item.SubItems[itemsindex++].Text;
                txtadcvalue.Text = item.SubItems[itemsindex++].Text;
                txtgata1beign.Text = item.SubItems[itemsindex++].Text;
                txtgate1end.Text = item.SubItems[itemsindex++].Text;
                txtgate2begin.Text = item.SubItems[itemsindex++].Text;
                txtgate2end.Text = item.SubItems[itemsindex++].Text;
                txtEEorE.Text = item.SubItems[itemsindex++].Text;
                txtwaveshowbegin.Text = item.SubItems[itemsindex++].Text;
                txtVEC.Text = item.SubItems[itemsindex++].Text;      

            }
            catch (Exception ex)
            {

            }
        }

        private void cmdNodeSave_Click(object sender, EventArgs e)
        {
            ListViewItem lvi=null;//= new ListViewItem();
            this.lstHostPllList.BeginUpdate();

            if(cbosensorType.Text=="")
            {
                MessageBox.Show("请选择传感器类型!", "提示");
                return;
            }

            if (txtSersorID.Text == "")
            {
                MessageBox.Show("请选择传感器编号!", "提示");
                return;
            }       

            int itemsindex = 0;
            if (txtSersorID.Text.Length == 1)
                txtSersorID.Text = "0" + txtSersorID.Text;
            //// 遍历ListView所有项
            foreach (ListViewItem item in this.lstHostPllList.Items)//遍历                      
            {
                if(item.Text== txtNodeID.Text && item.SubItems[1].Text == cbosensorType.Text && item.SubItems[2].Text==txtSersorID.Text )  //修改
                {
                    itemsindex = 3;
                    item.SubItems[itemsindex++].Text = (txtmin.Text);
                    item.SubItems[itemsindex++].Text = (txtmax.Text);
                    item.SubItems[itemsindex++].Text = (txtwavewidth.Text);
                    item.SubItems[itemsindex++].Text = (txtgain.Text);
                    item.SubItems[itemsindex++].Text = (txtadcvalue.Text);
                    item.SubItems[itemsindex++].Text = (txtgata1beign.Text);
                    item.SubItems[itemsindex++].Text = (txtgate1end.Text);
                    item.SubItems[itemsindex++].Text = (txtgate2begin.Text);
                    item.SubItems[itemsindex++].Text = (txtgate2end.Text);
                    item.SubItems[itemsindex++].Text = (txtEEorE.Text);
                    item.SubItems[itemsindex++].Text = (txtwaveshowbegin.Text);
                    item.SubItems[itemsindex++].Text = (txtVEC.Text);                  
                    Access.T_NodeItemUpdate(txtNodeID.Text, cbosensorType.Text  , txtmin.Text, txtmax.Text, 
                        txtwavewidth.Text, txtgain.Text, txtadcvalue.Text, txtgata1beign.Text, txtgate1end.Text, txtgate2begin.Text,
                       txtgate2end.Text, txtEEorE.Text, txtwaveshowbegin.Text, txtVEC.Text, txtSersorID.Text);
                    lvi = item;
                    break;
                }
            }

            if (lvi == null)
            {
                lvi = new ListViewItem();
                lvi.Text = txtNodeID.Text;                
                lvi.SubItems.Add(cbosensorType.Text);
                lvi.SubItems.Add(txtSersorID.Text);   
                lvi.SubItems.Add(txtmin.Text);
                lvi.SubItems.Add(txtmax.Text);
                lvi.SubItems.Add(txtwavewidth.Text);
                lvi.SubItems.Add(txtgain.Text);
                lvi.SubItems.Add(txtadcvalue.Text);
                lvi.SubItems.Add(txtgata1beign.Text);
                lvi.SubItems.Add(txtgate1end.Text);
                lvi.SubItems.Add(txtgate2begin.Text);
                lvi.SubItems.Add(txtgate2end.Text);
                lvi.SubItems.Add(txtEEorE.Text);
                lvi.SubItems.Add(txtwaveshowbegin.Text);
                lvi.SubItems.Add(txtVEC.Text);               
                this.lstHostPllList.Items.Add(lvi);
                Access.T_NodeItemAdd(txtNodeID.Text,cbosensorType.Text
                       ,txtmin.Text,txtmax.Text,txtwavewidth.Text,txtgain.Text,txtadcvalue.Text,txtgata1beign.Text,txtgate1end.Text,txtgate2begin.Text,
                       txtgate2end.Text, txtEEorE.Text,txtwaveshowbegin.Text,txtVEC.Text,txtSersorID.Text);
            }

            Access.T_NodemonitorAdd(txtNodeID.Text);
            this.lstHostPllList.EndUpdate();
        }

        private void cmdNodeDel_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem lvi in lstHostPllList.SelectedItems)  //选中项遍历
            {
                lstHostPllList.Items.RemoveAt(lvi.Index); // 按索引移除
                Access.T_NodeItemDel(lvi.Text, lvi.SubItems[2].Text, lvi.SubItems[1].Text);
            }
        }


        private void cboNodeType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if(cboNodeType.SelectedIndex == 0)
            {
                cboworkmode.Items.Clear();
                cboworkmode.Items.Add("唤醒");
                cboworkmode.SelectedIndex = 0;
            }
            if (cboNodeType.SelectedIndex == 0)
            {
                cboworkmode.Items.Clear();
                cboworkmode.Items.Add("唤醒");
                cboworkmode.Items.Add("常电");
                cboworkmode.SelectedIndex = 0;
            }
        }

        private void lstHostPllList_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void cmdSendPllList_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen == true)
                {                                 

                    List<string> list = new List<string>();
                    foreach (ListViewItem item in this.lstMaster.Items)
                    {
                        if (item.Text == txtMastID.Text) //一次只能设置一个主节点ID下的子节点号
                        {
                            list.Add(item.SubItems[2].Text.Substring(0, 2) + item.SubItems[1].Text.Substring(0, 2) + item.SubItems[1].Text.Substring(2, 2));                            
                        }
                    }
                    int count=0;
                    byte[] bytes = productionmessage.MasterNode(txtMastID.Text,list,cboVersion.Text);

                    //serialPort1.Write(WriteBuffer, 0, index);
                    serialPort1.Write(bytes, 0, bytes.Length);

                    string log = "";
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        log = log + " " + bytes[i].ToString("x2");
                    }

                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID="";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);

                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time +">>" + log+ "\r\n";
                        //让文本框获取焦点 
                        this.rtxtMsg.Focus();
                        //设置光标的位置到文本尾 
                        this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        //滚动到控件光标处 
                        this.rtxtMsg.ScrollToCaret();
                    }));

                    
                }
            
                try
                {
                    //if (tcpClient != null && tcpClient.Connected == true)   //判断客户端是否连接
                    {
                        //if (textBox_Send.Text.Length > 0)     //判断发送数据是否为空
                        //{
                        //    byte[] buffer = System.Text.Encoding.Default.GetBytes(textBox_Send.Text);//将字符串转换为byte数组
                        //    newworkStream.Write(buffer, 0, buffer.Length);    //服务器向客户端发送消息
                        //    textBox_Log.AppendText(DateTime.Now + "--发送数据：" + textBox_Send.Text + "\r\n");  //消息提示
                        //    sendCount += buffer.Length;    //统计发送数据总长度
                        //    label_sendcount.Text = "发送：" + sendCount + "字节";   //显示发送数据长度
                        //    textBox_Send.Text = "";        //清空数据编辑框
                        //}


                        //newworkStream.Write(buffer, 0, buffer.Length);    //服务器向客户端发送消息
                    }
                   // else rtxtMsg.AppendText("客户端Unconnected！\r\n");    //消息提示
                }
                catch
                {
                    rtxtMsg.AppendText("客户端Unconnected！\r\n");      //消息提示
                }

            }
            catch (Exception ex)
            {
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }

        }

        private void cmdSensorSet_Click(object sender, EventArgs e)
        {
            if (lstHostPllList.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择一个传感器！", "提示");
                return;
            }
            try
            {
                if (serialPort1.IsOpen == true)
                {
                    //fe fe 01 00 00 ff 
                    int index = 0;
                    int nodecount = 0;
                    int number = 0;
                    string hexString = "";
                    int itemsindex = 0;
                    byte[] WriteBuffer = new byte[300];

                    WriteBuffer[index++] = 0xff; //0
                    WriteBuffer[index++] = 0xff; //1
                    WriteBuffer[index++] = 0xff; //2               

                    WriteBuffer[index++] = 0x01;  //3
                    WriteBuffer[index++] = 0x01;  //4
                    WriteBuffer[index++] = 0x01;  //5
                    WriteBuffer[index++] = 0x00;  //6
                    WriteBuffer[index++] = 0x00;  //7


                    ListViewItem itemMaster = this.lstMaster.SelectedItems[0];

                    hexString = itemMaster.Text.Substring(0, 2);
                    number = Convert.ToInt32(hexString, 16); // 转换为整数
                    WriteBuffer[index++] = (byte)number;  //8-13 主节点ID
                    hexString = itemMaster.Text.Substring(2, 2);
                    number = Convert.ToInt32(hexString, 16); // 转换为整数
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;  //13

                    ListViewItem itemNode = this.lstHostPllList.SelectedItems[0];
                    hexString = itemNode.Text.Substring(0, 2);
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;  //8-13 子节点ID
                    hexString = itemNode.Text.Substring(2, 2);
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;


                    hexString = itemMaster.SubItems[2].Text.Substring(0, 2);  // 硬件型号(1bits)
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x01;                    

                    WriteBuffer[index++] = 0xEC;   //EC:设置传感器

                    hexString = itemNode.SubItems[1].Text.Substring(0, 2); // 传感器类别
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;

                    itemsindex = 2;
                    hexString = itemNode.SubItems[itemsindex++].Text;              //传感器编号       
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);
                    WriteBuffer[index++] = (byte)((number & 0xff));


                    WriteBuffer[index++] = 0x00;  //19
                    WriteBuffer[index++] = 0x00;  //17
                    WriteBuffer[index++] = 0x00;  //18

                    WriteBuffer[index++] = 0x00;  //17
                    WriteBuffer[index++] = 0x00;  //18 下位机返回成功标识

                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x1A;  //24  数据长度

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //25  平均等级 byte[25-26]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //26

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //27  最大厚度       	 byte[27-28]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //28

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //29   始波宽度      	 byte[29-30]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //30

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //21  增益             	 byte[31-32]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //32

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //33  波高              	 byte[33-34]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //34

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //35  闸门一开始    	 byte[35-36]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //36

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //37   闸门一截止     	 byte[37-38]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //38

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //39  闸门二开始     	 byte[39-40]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //40

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //41  闸门二截止    	 byte[41-42]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //42

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //43  单双波            	 byte[43-44]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //44

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //45  起始位             	 byte[45-46]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //46

                    hexString = itemNode.SubItems[itemsindex++].Text;
                    number = Convert.ToInt32(hexString, 10);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //47  声速     	    	 byte[47-48]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //48

                    WriteBuffer[index++] = 0x00; // LORA子节点工作模式 0001节点长供电   0002节点主动上传
                    WriteBuffer[index++] = 0x02;

                    byte[] crc16 = new byte[2];
                    crc16 = LogManager.CRCCalc(WriteBuffer, index, 3);

                    WriteBuffer[index++] = crc16[1];    //低8位
                    WriteBuffer[index++] = crc16[0];    //高8位

                    WriteBuffer[index++] = 0xff;
                    WriteBuffer[index++] = 0xff;
                    WriteBuffer[index++] = 0xff;

                    string log = "";
                    for (int i = 0; i < index; i++)
                    {
                        log = log + " " + WriteBuffer[i].ToString("x2");
                    }
                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " +  Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);
                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        this.rtxtMsg.Focus();
                        //设置光标的位置到文本尾 
                        this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        //滚动到控件光标处 
                        this.rtxtMsg.ScrollToCaret();
                    }));
                    serialPort1.Write(WriteBuffer, 0, index);


                    



                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }


        }
        private void cmdNodeItem_Click(object sender, EventArgs e)
        {
            if (lstHostPllList.Items.Count== 0)
            {
                MessageBox.Show("请添加传感器！", "提示");
                return;
            }
            if (lstMaster.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择一个子节点！", "提示");
                return;
            }
            try
            {
                if (serialPort1.IsOpen == true)
                {
                    
                    List<string> strings = new List<string>();

                    foreach (ListViewItem item2 in this.lstHostPllList.Items)
                    {
                        strings.Add(item2.SubItems[1].Text.Substring(0, 2)+ item2.SubItems[2].Text); // 传感器类别(1bits)                      
                        
                    }


                    ListViewItem item = this.lstMaster.SelectedItems[0];

                    int number = 0;
                    string hexString = "";// item.SubItems[3].Text;
                    if (checkBox1.Checked == true)
                        hexString = "9999";
                    else
                        hexString = item.SubItems[3].Text;

                    string wrokm = "0003";
                    if (item.SubItems[6].Text == "调试")
                        wrokm = "0003";
                    else
                        wrokm = "0004";

                    byte[] bytes = productionmessage.ChildNode(item.Text, item.SubItems[1].Text, item.SubItems[2].Text.Substring(0, 2), hexString, strings, wrokm, item.SubItems[4].Text);

                    string log = "";
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        log = log + " " + bytes[i].ToString("x2");
                    }
                    serialPort1.Write(bytes, 0, bytes.Length);

                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);
                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        //this.rtxtMsg.Focus();
                        ////设置光标的位置到文本尾 
                        //this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        ////滚动到控件光标处 
                        //this.rtxtMsg.ScrollToCaret();
                    }));
                 
                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "错误");
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }

        }

        private void serialPort1_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            string s = "";
            int count = serialPort1.BytesToRead;
            byte[] data = new byte[count];
            serialPort1.Read(data, 0, count);         
            timDataReceivedDelay.Interval = 100;//延时 ms
            timDataReceivedDelay.Start();
            foreach (byte item in data)
            {
                s = Convert.ToString(item, 16).ToUpper();
                if (s.Length == 1)
                    s = "0" + s;
                strReceived2 = strReceived2 +" " + s ;               

            }
        }

        private void txtWakeUpTime_Leave(object sender, EventArgs e)
        {
            VerifyText(txtWakeUpTime);
        }

        private void txtmin_Leave(object sender, EventArgs e)
        {
            VerifyText(txtmin);
        }

        private void txtmax_Leave(object sender, EventArgs e)
        {
            VerifyText(txtmax);
        }

        private void txtwavewidth_Leave(object sender, EventArgs e)
        {
            VerifyText(txtwavewidth);
        }

        private void txtgain_Leave(object sender, EventArgs e)
        {
            VerifyText(txtgain);
        }

        private void txtadcvalue_Leave(object sender, EventArgs e)
        {
            VerifyText(txtadcvalue);
        }

        private void txtgata1beign_Leave(object sender, EventArgs e)
        {
            VerifyText(txtgata1beign);
        }

        private void txtgate1end_Leave(object sender, EventArgs e)
        {
            VerifyText(txtgate1end);
        }

        private void txtgate2begin_Leave(object sender, EventArgs e)
        {
            VerifyText(txtgate2begin);
        }

        private void txtgate2end_Leave(object sender, EventArgs e)
        {
            VerifyText(txtgate2end);
        }

        private void txtEEorE_Leave(object sender, EventArgs e)
        {
            VerifyText(txtEEorE);
        }

        private void txtwaveshowbegin_Leave(object sender, EventArgs e)
        {
            VerifyText(txtwaveshowbegin);
        }

        private void txtVEC_Leave(object sender, EventArgs e)
        {
            VerifyText(txtVEC);
        }

        private void splitContainer2_SplitterMoved(object sender, SplitterEventArgs e)
        {

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void cmdMessageparsing_Click(object sender, EventArgs e)
        {
            rtxtParsing.Text = "";
            string strtemp = "";
            strtemp = this.rtxtMessage.Text;
            try
            {
                if (checkBox2.Checked == true)
                    strtemp = "FFFFFF" + strtemp + "FFFFFF";

                List<string> nodes = StringSplit(strtemp);
                for (int i = 0; i < nodes.Count; i++)
                {
                    string NodeID = "";
                    rtxtParsing.Text +=(i+1).ToString()+":"+  Messageparsing(nodes[i], out NodeID)+"\r\n";
                }

                
                
            }
            catch(Exception ex) { 
            }
        }

        private void cmdMessageClr_Click(object sender, EventArgs e)
        {
            rtxtMessage.Text = "";
            rtxtParsing.Text = "";
        }

        private void cmdSelLog_Click(object sender, EventArgs e)
        {
            string sql = "";

            if (this.txtSelNodeID.Text=="")
            {
                 sql = "SELECT times, parsing,logs,NodeID " +
                " FROM  T_commlog  where times>=#"+this.dateTimePicker1.Text+ "# and times<=#"+this.dateTimePicker2.Text+"#  order by times DESC";// WHERE   (UserName = '"+ user + "') AND (Pass = '"+ pass + "') ";
            }
            else
            {

                sql = "SELECT times, parsing,logs,NodeID " +
                " FROM  T_commlog  where NodeID='"+ txtSelNodeID.Text + "' and times>=#"+this.dateTimePicker1.Text+ "# and times<=#"+this.dateTimePicker2.Text+"#   ";// WHERE   (UserName = '"+ user + "') AND (Pass = '"+ pass + "') ";
               if(this.textBox1.Text!=" ")
                {
                    sql = sql + "  and parsing like '%" + textBox1.Text + "%'  ";
                }
                sql = sql + "  order by times DESC ";
            }

            DataTable DT = Access.Get(sql);

            lstLogs.Items.Clear();
            for(int i=0; i<DT.Rows.Count; i++)
            {
                ListViewItem lvi = new ListViewItem();
                lvi.Text = DT.Rows[i]["times"].ToString();
                lvi.SubItems.Add(DT.Rows[i]["NodeID"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["parsing"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["logs"].ToString());
       
                this.lstLogs.Items.Add(lvi);
            }
        }


        private void button1_Click(object sender, EventArgs e)
        {
            if (serialPort1.IsOpen == true)
            {
                serialPort1.Write("ADC1");
            }

                //foreach (ListViewItem lvi in listView2.SelectedItems)  //选中项遍历
                //{
                //    listView2.Items.RemoveAt(lvi.Index); // 按索引移除
                //    Access.T_NodemonitorDel(lvi.Text);
                //}

                ////string  time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                ////Access.T_commLog( time, "8010", "","");


                //// string sql = "SELECT NodeID, times,values1,logs " +
                ////    " FROM  T_Nodemonitor ";
                //// DataTable DT = Access.Get(sql);

                //// listView2.Items.Clear();
                //// for (int i = 0; i < DT.Rows.Count; i++)
                //// {
                ////     ListViewItem lvi = new ListViewItem();
                ////     lvi.Text = DT.Rows[i]["NodeID"].ToString();
                ////     lvi.SubItems.Add(DT.Rows[i]["times"].ToString());
                ////     lvi.SubItems.Add(DT.Rows[i]["values1"].ToString());
                ////     lvi.SubItems.Add(DT.Rows[i]["logs"].ToString());
                ////     this.listView2.Items.Add(lvi);
                //// }
            }

        private void listView2_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            System.Windows.Forms.ListView listview = (System.Windows.Forms.ListView)sender;
            ListViewItem lstrow = listview.GetItemAt(e.X, e.Y);
            System.Windows.Forms.ListViewItem.ListViewSubItem lstcol = lstrow.GetSubItemAt(e.X, e.Y);
            string strText = lstcol.Text;
            try
            {
                Clipboard.SetDataObject(strText);
                MessageBox.Show("已复制:" + strText, "提示");
                //notifyIcon1.Visible = true;
                //string info = string.Format("内容【{0}】已经复制到剪贴板", strText);
                //notifyIcon1.ShowBalloonTip(1500, "提示", info, ToolTipIcon.Info);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
           // Boolean blHa = false;
           // string sql = "SELECT NodeID, times,values1,logs " +
           //   " FROM  T_Nodemonitor ";
           // DataTable DT = Access.Get(sql);
           // //listView2.BeginUpdate();
           //// listView2.Items.Clear();
           // for (int i = 0; i < DT.Rows.Count; i++)
           // {
           //     blHa = false;
           //     foreach (ListViewItem item in this.listView2.Items)
           //     {
           //         if(DT.Rows[i]["NodeID"].ToString()==item.Text)
           //         {
           //             if (item.SubItems[1].Text != DT.Rows[i]["times"].ToString())
           //             {
           //                 item.SubItems[1].Text = DT.Rows[i]["times"].ToString();
           //                 item.SubItems[2].Text = DT.Rows[i]["values1"].ToString();
           //                 item.SubItems[3].Text = DT.Rows[i]["logs"].ToString();
           //             }
           //             blHa = true;
           //             break;
           //         }
           //     }
           //     if (blHa == false)
           //     {
           //         ListViewItem lvi = new ListViewItem();
           //         lvi.Text = DT.Rows[i]["NodeID"].ToString();
           //         lvi.SubItems.Add(DT.Rows[i]["times"].ToString());
           //         lvi.SubItems.Add(DT.Rows[i]["values1"].ToString());
           //         lvi.SubItems.Add(DT.Rows[i]["logs"].ToString());
           //         this.listView2.Items.Add(lvi);
           //     }
           // }
           //// listView2.EndUpdate();
        }

        private void txtmax_TextChanged(object sender, EventArgs e)
        {

        }

        private void cmdMastAdd_Click(object sender, EventArgs e)
        {

            ListViewItem lvi = null;//= new ListViewItem();
            this.lstMaster.BeginUpdate();
            // 遍历ListView所有项 修改

            if (this.txtMastID.Text == "")
            {
                MessageBox.Show("请选填写主节点编号!", "提示");
                return;
            }
            if (txtNodeID.Text == "")
            {
                MessageBox.Show("请选填写子节点编号!", "提示");
                return;
            }
            if (cboNodeType.Text=="")
            {
                MessageBox.Show("请选择硬件类型!", "提示");
                return;
            }          

                 if (cboVersion.Text == "")
            {
                MessageBox.Show("请选择版本!", "提示");
                return;
            }

            if (cboworkmode.Text == "")
            {
                MessageBox.Show("请选择工作模式!", "提示");
                return;
            }


            if (txtWakeUpTime.Text == "")
            {
                MessageBox.Show("请填写唤醒时间!", "提示");
                return;
            }

            if (txtSensorupdatatime.Text == "")
            {
                MessageBox.Show("请填写传感器数据上传间隔!", "提示");
                return;
            }

            foreach (ListViewItem item in this.lstMaster.Items)
            {
                if ( item.SubItems[1].Text == txtNodeID.Text )
                {
                    lvi = item;
                   // lvi.Text = txtMastID.Text;                   
                    lvi.SubItems[2].Text=cboNodeType.Text;
                    lvi.SubItems[3].Text=txtWakeUpTime.Text;
                    lvi.SubItems[4].Text = txtSensorupdatatime.Text;
                    lvi.SubItems[5].Text = cboVersion.Text;
                    lvi.SubItems[6].Text = cboworkmode.Text;
                    Access.T_MasterUpdata(txtMastID.Text, txtNodeID.Text, cboNodeType.Text, (cboNodeType.SelectedIndex + 1).ToString(), txtWakeUpTime.Text, txtSensorupdatatime.Text, cboVersion.Text,cboworkmode.Text);
                    break;
                }


            }

            if (lvi == null)
            {
                lvi = new ListViewItem();
                lvi.Text = txtMastID.Text;
                lvi.SubItems.Add(txtNodeID.Text);    
                lvi.SubItems.Add(cboNodeType.Text);
                lvi.SubItems.Add(txtWakeUpTime.Text);
                lvi.SubItems.Add(txtSensorupdatatime.Text);
                lvi.SubItems.Add(cboVersion.Text);
                lvi.SubItems.Add(cboworkmode.Text);

                this.lstMaster.Items.Add(lvi);
                Access.T_MasterAdd(txtMastID.Text, txtNodeID.Text, cboNodeType.Text, (cboNodeType.SelectedIndex + 1).ToString(), txtWakeUpTime.Text, txtSensorupdatatime.Text, cboVersion.Text, cboworkmode.Text);
            }

            //修改版本号，主节点号相同的子节点所有软件版号都应相同
            foreach (ListViewItem item in this.lstMaster.Items)
            {
                if (item.Text == txtMastID.Text)
                {
                    lvi = item;
                    //// lvi.Text = txtMastID.Text;                   
                    //lvi.SubItems[2].Text = cboNodeType.Text;
                    //lvi.SubItems[3].Text = txtWakeUpTime.Text;
                    lvi.SubItems[5].Text = cboVersion.Text;   
                }
            }            
           Access.T_MasterUpdataVersion(txtMastID.Text, cboVersion.Text);
          this.lstMaster.EndUpdate();         

        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void txtMastID_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtMastID);
        }

        private void txtMastID_Leave(object sender, EventArgs e)
        {
            VerifyText(txtMastID);
        }

        private void txtSensorupdatatime_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputNumber(e, txtSensorupdatatime);
        }

        private void txtSensorupdatatime_Leave(object sender, EventArgs e)
        {
            VerifyText(txtSensorupdatatime);
        }

        private void txtSersorID_KeyPress(object sender, KeyPressEventArgs e)
        {
            
        }

        private void txtSersorID_Leave(object sender, EventArgs e)
        {
          
        }

        private void lstMaster_MouseClick(object sender, MouseEventArgs e)
        {
            System.Windows.Forms.ListView listView = (System.Windows.Forms.ListView)sender;
            ListViewItem item = listView.GetItemAt(e.X, e.Y);
     
            txtMastID.Text = item.Text;
            txtNodeID.Text = item.SubItems[1].Text;
            cboNodeType.Text = item.SubItems[2].Text;
            txtWakeUpTime.Text = item.SubItems[3].Text;
            cboVersion.Text = item.SubItems[5].Text;
            cboworkmode.Text = item.SubItems[6].Text;

            string sql = "SELECT  NodeID,SensorType,min1,max1,wavewidth,gain,adcvalue," +
                " gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC,sensorID " +
                " FROM  T_NodeItem where  NodeID='" + item.SubItems[1].Text + "' order by SensorType,sensorID";// WHERE   (UserName = '"+ user + "') AND (Pass = '"+ pass + "') ";
            DataTable DT = Access.Get(sql);
            this.lstHostPllList.Items.Clear();
            for (int i = 0; i < DT.Rows.Count; i++)
            {
                ListViewItem lvi = new ListViewItem();
                lvi.Text = DT.Rows[i]["NodeID"].ToString(); //DT.Rows[i][""].ToString()                              
                lvi.SubItems.Add(DT.Rows[i]["SensorType"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["sensorID"].ToString());         
                lvi.SubItems.Add(DT.Rows[i]["min1"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["max1"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["wavewidth"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["gain"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["adcvalue"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["gata1beign"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["gate1end"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["gate2begin"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["gate2end"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["EEorE"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["waveshowbegin"].ToString());
                lvi.SubItems.Add(DT.Rows[i]["VEC"].ToString());

                this.lstHostPllList.Items.Add(lvi);
            }

        }

        private void cmdMastDel_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem lvi in lstMaster.SelectedItems)  //选中项遍历
            {
                lstMaster.Items.RemoveAt(lvi.Index); // 按索引移除
                Access.T_MasterDel(lvi.Text, lvi.SubItems[1].Text);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {

            string sql = "";
            if (MessageBox.Show("确认删除","提示",MessageBoxButtons.YesNo) == DialogResult.Yes)
            {

                foreach (ListViewItem lvi in lstLogs.SelectedItems)  //选中项遍历
                {                  
                    sql = "delete FROM  T_commlog  where NodeID='" + lvi.SubItems[1].Text + "' and times=#" + lvi.Text + "# ";// WHERE   (UserName = '"+ user + "') AND (Pass = '"+ pass + "') ";
                    if (Access.Delete(sql) == true)
                    {
                        lstLogs.Items.RemoveAt(lvi.Index); // 按索引移除
                    }
                }
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Clipboard.SetDataObject(strJiexi);
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            //Form2_1 frm = new Form2_1();
            //frm.setPoint(Point_YuanTu, Point_FFT, rtxtParsing.Text);
            //frm.ShowDialog();

            string strtemp = "";
            strtemp = this.rtxtMessage.Text;
            
            if (checkBox2.Checked == true)
                    strtemp = "FFFFFF" + strtemp + "FFFFFF";

                string NodeID = "";
            string strRen = Messageparsing(strtemp, out NodeID);
            Form3 frm = new Form3();
            frm.setPoint(Point_YuanTu, Point_FFT, strRen);
            frm.ShowDialog();


        }

        private void cbosensorType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if(cbosensorType.Text== "01：腐蚀" || cbosensorType.Text == "05：应力")
            {
                txtmin.Enabled = true;
                txtmax.Enabled = true;
                txtwavewidth.Enabled = true;
                txtgain.Enabled = true;
                txtadcvalue.Enabled = true;
                txtgata1beign.Enabled = true;
                txtgate1end.Enabled = true;
                txtgate2begin.Enabled = true;
                txtgate2end.Enabled = true;
                txtEEorE.Enabled = true;
                txtwaveshowbegin.Enabled = true;
                txtVEC.Enabled = true;               
            }
            else
            {
                txtmin.Text = "0";
                txtmax.Text = "0";
                txtwavewidth.Text = "0";
                txtgain.Text = "0";
                txtadcvalue.Text = "0";
                txtgata1beign.Text = "0";
                txtgate1end.Text = "0";
                txtgate2begin.Text = "0";
                txtgate2end.Text = "0";
                txtEEorE.Text = "0";
                txtwaveshowbegin.Text = "0";
                txtVEC.Text = "0";

                txtmin.Enabled = false;
                txtmax.Enabled = false;
                txtwavewidth.Enabled = false;
                txtgain.Enabled = false;
                txtadcvalue.Enabled = false;
                txtgata1beign.Enabled = false;
                txtgate1end.Enabled = false;
                txtgate2begin.Enabled = false;
                txtgate2end.Enabled = false;
                txtEEorE.Enabled = false;
                txtwaveshowbegin.Enabled = false;
                txtVEC.Enabled = false;
            }
        }


        private void lstLogs_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            //System.Windows.Forms.ListView listview = (System.Windows.Forms.ListView)sender;
            //ListViewItem lstrow = listview.GetItemAt(e.X, e.Y);
            //System.Windows.Forms.ListViewItem.ListViewSubItem lstcol = lstrow.GetSubItemAt(e.X, e.Y);
            System.Windows.Forms.ListView listView = (System.Windows.Forms.ListView)sender;
            ListViewItem item = listView.GetItemAt(e.X, e.Y);               
              string strText = item.SubItems[3].Text;
            try
            {
                //MessageBox.Show( strText, "提示");
                string NodeID = "";
               string strRen = Messageparsing(strText, out NodeID);
                Form3 frm = new Form3();
                frm.setPoint(Point_YuanTu, Point_FFT, strRen);
                frm.ShowDialog();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        private void lstLogs_MouseClick(object sender, MouseEventArgs e)
        {
            System.Windows.Forms.ListView listView = (System.Windows.Forms.ListView)sender;
            ListViewItem item = listView.GetItemAt(e.X, e.Y);
            //txtSelNodeID.Text = item.SubItems[1].Text;

            if (e.Button == MouseButtons.Right)
            {
                System.Windows.Forms.ListViewItem.ListViewSubItem lstcol = item.GetSubItemAt(e.X, e.Y);
                string strText = lstcol.Text;
                Clipboard.SetDataObject(strText);
                MessageBox.Show("已复制:" + strText, "提示");
               
            }
        }

        private void lstLogs_SelectedIndexChanged(object sender, EventArgs e)
        {
          
        }

        private void button10_Click(object sender, EventArgs e)
        {
            ListViewItem lvi = null;//= new ListViewItem();
            this.lstStandard.BeginUpdate();
            int itemsindex = 0;
            //// 遍历ListView所有项
            foreach (ListViewItem item in this.lstStandard.Items)//遍历                      
            {
                if (item.Text == txtSTThick.Text)  //修改
                {
                    item.SubItems[1].Text = (txtSTMin.Text);
                    item.SubItems[2].Text = (txtSTmax.Text);
                    item.SubItems[3].Text = (txtSTwavewidth.Text);
                    item.SubItems[4].Text = (txtSTgain.Text);
                    item.SubItems[5].Text = (txtSTsadcvalue.Text);
                    item.SubItems[6].Text = (txtSTgata1beign.Text);
                    item.SubItems[7].Text = (txtSTgate1end.Text);
                    item.SubItems[8].Text = (txtSTgate2begin.Text);
                    item.SubItems[9].Text = (txtSTgate2end.Text);
                    item.SubItems[10].Text = (txtSTEEorE.Text);
                    item.SubItems[11].Text = (txtSTwaveshowbegin.Text);
                    item.SubItems[12].Text = (txtSTVEC.Text);
                    Access.T_StandardUpdata(txtSTThick.Text, txtSTMin.Text, txtSTmax.Text, txtSTwavewidth.Text, txtSTgain.Text, txtSTsadcvalue.Text, txtSTgata1beign.Text, txtSTgate1end.Text, txtSTgate2begin.Text,
                    txtSTgate2end.Text, txtSTEEorE.Text, txtSTwaveshowbegin.Text, txtSTVEC.Text);
                    lvi = item;
                    break;
                }
            }

            if (lvi == null)
            {
                lvi = new ListViewItem();
                lvi.Text = txtSTThick.Text;
                lvi.SubItems.Add(txtSTMin.Text);
                lvi.SubItems.Add(txtSTmax.Text);
                lvi.SubItems.Add(txtSTwavewidth.Text);
                lvi.SubItems.Add(txtSTgain.Text);
                lvi.SubItems.Add(txtSTsadcvalue.Text);
                lvi.SubItems.Add(txtSTgata1beign.Text);
                lvi.SubItems.Add(txtSTgate1end.Text);
                lvi.SubItems.Add(txtSTgate2begin.Text);
                lvi.SubItems.Add(txtSTgate2end.Text);
                lvi.SubItems.Add(txtSTEEorE.Text);
                lvi.SubItems.Add(txtSTwaveshowbegin.Text);
                lvi.SubItems.Add(txtSTVEC.Text);          
                this.lstStandard.Items.Add(lvi);
                Access.T_StandardAdd(txtSTThick.Text, txtSTMin.Text, txtSTmax.Text, txtSTwavewidth.Text, txtSTgain.Text, txtSTsadcvalue.Text, txtSTgata1beign.Text, txtSTgate1end.Text, txtSTgate2begin.Text,
                    txtSTgate2end.Text, txtSTEEorE.Text, txtSTwaveshowbegin.Text, txtSTVEC.Text);

            }

           // Access.T_NodemonitorAdd(txtNodeID.Text);
            this.lstStandard.EndUpdate();
        }

        private void lstStandard_MouseClick(object sender, MouseEventArgs e)
        {
            System.Windows.Forms.ListView listView = (System.Windows.Forms.ListView)sender;
            ListViewItem item = listView.GetItemAt(e.X, e.Y);           

            try
            {
                int itemsindex = 1;
                txtSTThick.Text = item.Text;
                txtSTMin.Text = item.SubItems[itemsindex++].Text;

                txtSTmax.Text = item.SubItems[itemsindex++].Text;
                txtSTwavewidth.Text = item.SubItems[itemsindex++].Text;
                txtSTgain.Text = item.SubItems[itemsindex++].Text;
                txtSTsadcvalue.Text = item.SubItems[itemsindex++].Text;
                txtSTgata1beign.Text = item.SubItems[itemsindex++].Text;
                txtSTgate1end.Text = item.SubItems[itemsindex++].Text;
                txtSTgate2begin.Text = item.SubItems[itemsindex++].Text;
                txtSTgate2end.Text = item.SubItems[itemsindex++].Text;
                txtSTEEorE.Text = item.SubItems[itemsindex++].Text;
                txtSTwaveshowbegin.Text = item.SubItems[itemsindex++].Text;
                txtSTVEC.Text = item.SubItems[itemsindex++].Text;               

            }
            catch (Exception ex)
            {

            }
        }

        private void cboStandard_SelectedIndexChanged(object sender, EventArgs e)
        {
           string sql = "select thickness,min1,max1,wavewidth,gain,adcvalue, gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC " +
                " FROM  t_standard where thickness='"+ cboStandard.Text + "'";
            DataTable DTst = Access.Get(sql);
            if(DTst.Rows.Count > 0)
            {
                int i = 0;
                txtmin.Text = DTst.Rows[i]["min1"].ToString();
                txtmax.Text = DTst.Rows[i]["max1"].ToString();
                txtwavewidth.Text = DTst.Rows[i]["wavewidth"].ToString();
                txtgain.Text = DTst.Rows[i]["gain"].ToString();
                txtadcvalue.Text = DTst.Rows[i]["adcvalue"].ToString();
                txtgata1beign.Text = DTst.Rows[i]["gata1beign"].ToString();
                txtgate1end.Text = DTst.Rows[i]["gate1end"].ToString();
                txtgate2begin.Text = DTst.Rows[i]["gate2begin"].ToString();
                txtgate2end.Text = DTst.Rows[i]["gate2end"].ToString();
                txtEEorE.Text = DTst.Rows[i]["EEorE"].ToString();
                txtwaveshowbegin.Text = DTst.Rows[i]["waveshowbegin"].ToString();
                txtVEC.Text = DTst.Rows[i]["VEC"].ToString();
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem lvi in lstStandard.SelectedItems)  //选中项遍历
            {
                lstStandard.Items.RemoveAt(lvi.Index); // 按索引移除
                Access.T_StandardDel(lvi.Text);
            }
            
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            cboStandard.Items.Clear();
           string sql = "select thickness,min1,max1,wavewidth,gain,adcvalue, gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC " +
                " FROM  t_standard ";
            DataTable DTst = Access.Get(sql);
            for (int i = 0; i < DTst.Rows.Count; i++)
            {               
                cboStandard.Items.Add(DTst.Rows[i]["thickness"].ToString());
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string sql = "";
            if (MessageBox.Show("确认删除", "提示", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {

              //  foreach (ListViewItem lvi in lstLogs.SelectedItems)  //选中项遍历
                {
                    sql = "delete FROM  T_commlog  ";// WHERE   (UserName = '"+ user + "') AND (Pass = '"+ pass + "') ";
                    if (Access.Delete(sql) == true)
                    {
                       // lstLogs.Items.RemoveAt(lvi.Index); // 按索引移除
                    }
                }
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen == true)
                {


                    byte[] bytes = productionmessage.ReadMasterNode();

                    //serialPort1.Write(WriteBuffer, 0, index);
                    serialPort1.Write(bytes, 0, bytes.Length);

                    string log = "";
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        log = log + " " + bytes[i].ToString("x2");
                    }

                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);

                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        this.rtxtMsg.Focus();
                        //设置光标的位置到文本尾 
                        this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        //滚动到控件光标处 
                        this.rtxtMsg.ScrollToCaret();
                    }));


                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            if (lstMaster.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择一个子节点！", "提示");
                return;
            }
            try
            {
                if (serialPort1.IsOpen == true)
                {
                    

                    //List<string> strings = new List<string>();

                    //foreach (ListViewItem item2 in this.lstHostPllList.Items)
                    //{
                    //    strings.Add(item2.SubItems[1].Text.Substring(0, 2) + item2.SubItems[2].Text); // 传感器类别(1bits)                      

                    //}


                    ListViewItem item = this.lstMaster.SelectedItems[0];

                    int number = 0;
                    string hexString = "";// item.SubItems[3].Text;
                    //if (checkBox1.Checked == true)
                    //    hexString = "9999";
                    //else
                    //    hexString = item.SubItems[3].Text;

                    byte[] bytes = productionmessage.ReadChildNode(item.Text, item.SubItems[1].Text);

                    string log = "";
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        log = log + " " + bytes[i].ToString("x2");
                    }
                    serialPort1.Write(bytes, 0, bytes.Length);

                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);
                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        //this.rtxtMsg.Focus();
                        ////设置光标的位置到文本尾 
                        //this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        ////滚动到控件光标处 
                        //this.rtxtMsg.ScrollToCaret();
                    }));

                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "错误");
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
        }

        private void button7_Click(object sender, EventArgs e)
        {
            if (lstHostPllList.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择一个传感器！", "提示");
                return;
            }
            try
            {
                if (serialPort1.IsOpen == true)
                {
                    //fe fe 01 00 00 ff 
                    int index = 0;
                    int nodecount = 0;
                    int number = 0;
                    string hexString = "";
                    byte[] WriteBuffer = new byte[300];

                    WriteBuffer[index++] = 0xff; //0
                    WriteBuffer[index++] = 0xff; //1
                    WriteBuffer[index++] = 0xff; //2               

                    WriteBuffer[index++] = 0x01;  //3
                    WriteBuffer[index++] = 0x01;  //4
                    WriteBuffer[index++] = 0x01;  //5
                    WriteBuffer[index++] = 0x00;  //6
                    WriteBuffer[index++] = 0x00;  //7


                    ListViewItem itemMaster = this.lstMaster.SelectedItems[0];

                    hexString = itemMaster.Text.Substring(0, 2);
                    number = Convert.ToInt32(hexString, 16); // 转换为整数
                    WriteBuffer[index++] = (byte)number;  //8-13 主节点ID
                    hexString = itemMaster.Text.Substring(2, 2);
                    number = Convert.ToInt32(hexString, 16); // 转换为整数
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;  //13

                    ListViewItem itemNode = this.lstHostPllList.SelectedItems[0];
                    hexString = itemNode.Text.Substring(0, 2);
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;  //8-13 子节点ID
                    hexString = itemNode.Text.Substring(2, 2);
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x00;


                    hexString = itemMaster.SubItems[2].Text.Substring(0, 2);  // 硬件型号(1bits)
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;
                    WriteBuffer[index++] = 0x01;

                    WriteBuffer[index++] = 0xAC;   //EC:设置传感器

                    hexString = itemNode.SubItems[1].Text.Substring(0, 2); // 传感器类别
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;

                    hexString = itemNode.SubItems[2].Text;              //传感器编号       
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);
                    WriteBuffer[index++] = (byte)((number & 0xff));


                    WriteBuffer[index++] = 0x00;  //19
                    WriteBuffer[index++] = 0x00;  //17
                    WriteBuffer[index++] = 0x00;  //18

                    WriteBuffer[index++] = 0x00;  //17
                    WriteBuffer[index++] = 0x00;  //18 下位机返回成功标识

                    WriteBuffer[index++] = 0x00;
                    WriteBuffer[index++] = 0x1A;  //24  数据长度
                 
                    number =0;
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //25  平均等级 byte[25-26]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //26
                                      
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //27  最大厚度       	 byte[27-28]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //28
                                       
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //29   始波宽度      	 byte[29-30]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //30

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //21  增益             	 byte[31-32]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //32

                   
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //33  波高              	 byte[33-34]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //34

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //35  闸门一开始    	 byte[35-36]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //36

                    
                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //37   闸门一截止     	 byte[37-38]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //38

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //39  闸门二开始     	 byte[39-40]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //40

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //41  闸门二截止    	 byte[41-42]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //42

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //43  单双波            	 byte[43-44]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //44

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //45  起始位             	 byte[45-46]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //46

                    WriteBuffer[index++] = (byte)((number >> 8) & 0xff);   //47  声速     	    	 byte[47-48]
                    WriteBuffer[index++] = (byte)((number & 0xff));        //48

                    WriteBuffer[index++] = 0x00; // LORA子节点工作模式 0001节点长供电   0002节点主动上传
                    WriteBuffer[index++] = 0x02;

                    byte[] crc16 = new byte[2];
                    crc16 = LogManager.CRCCalc(WriteBuffer, index, 3);

                    WriteBuffer[index++] = crc16[1];    //低8位
                    WriteBuffer[index++] = crc16[0];    //高8位

                    WriteBuffer[index++] = 0xff;
                    WriteBuffer[index++] = 0xff;
                    WriteBuffer[index++] = 0xff;

                    string log = "";
                    for (int i = 0; i < index; i++)
                    {
                        log = log + " " + WriteBuffer[i].ToString("x2");
                    }
                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);
                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        this.rtxtMsg.Focus();
                        //设置光标的位置到文本尾 
                        this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        //滚动到控件光标处 
                        this.rtxtMsg.ScrollToCaret();
                    }));
                    serialPort1.Write(WriteBuffer, 0, index);






                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }

        }

        private void button8_Click(object sender, EventArgs e)
        {
            if (lstMaster.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择一个子节点！", "提示");
                return;
            }
            try
            {
                if (serialPort1.IsOpen == true)
                {


                    //List<string> strings = new List<string>();

                    //foreach (ListViewItem item2 in this.lstHostPllList.Items)
                    //{
                    //    strings.Add(item2.SubItems[1].Text.Substring(0, 2) + item2.SubItems[2].Text); // 传感器类别(1bits)                      

                    //}


                    ListViewItem item = this.lstMaster.SelectedItems[0];

                    int number = 0;
                    string hexString = "";// item.SubItems[3].Text;
                    //if (checkBox1.Checked == true)
                    //    hexString = "9999";
                    //else
                    //    hexString = item.SubItems[3].Text;

                    byte[] bytes = productionmessage.ReadChildNodeUpcount(item.Text, item.SubItems[1].Text);

                    string log = "";
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        log = log + " " + bytes[i].ToString("x2");
                    }
                    serialPort1.Write(bytes, 0, bytes.Length);

                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    LogManager.Info(strReceived2 + "\r\n");
                    string NodeID = "";
                    string parsing = "发-> " + Messageparsing(log, out NodeID);
                    Access.T_commLog(time, parsing, log, NodeID);
                    this.Invoke(new MethodInvoker(delegate
                    {
                        this.rtxtMsg.Text = this.rtxtMsg.Text + time + ">>" + log + "\r\n";
                        //让文本框获取焦点 
                        //this.rtxtMsg.Focus();
                        ////设置光标的位置到文本尾 
                        //this.rtxtMsg.Select(this.rtxtMsg.TextLength, 0);
                        ////滚动到控件光标处 
                        //this.rtxtMsg.ScrollToCaret();
                    }));

                }
                else
                {
                    MessageBox.Show("请打开串口！", "提示");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "错误");
                LogManager.Info(ex.Message + ";" + ex.StackTrace + ";" + ex.Source);
            }
        }

        private void button11_Click(object sender, EventArgs e)
        {
            GetComList();
        }

        static TcpServer _server;
        static List<Socket> _clientList = new List<Socket>(); // 用于编号选择客户端
        public static Label label_state111; // 界面控件：绑定你的Label
        public static Form mainForm;



        // ====================== 2. 主程序：统一处理客户端接收数据 ======================
         void OnClientDataReceived(Socket client, byte[] buf,int len)
        {
            // 在这里写你的业务逻辑：解析协议、存库、转发、处理数据
            Console.WriteLine($"\n【主程序接收】{client.RemoteEndPoint}");

            for(int i=0;i<len; i++)
            {
                string s = Convert.ToString(buf[i], 16).ToUpper();
                if (s.Length == 1)
                    s = "0" + s;
                strReceived2 = strReceived2 + " " + s;
            }

            string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

           // this.Invoke(new MethodInvoker(delegate
           // {
            this.rtxtMsg.Text = time + "<<< REV:"+ client.RemoteEndPoint +" len:" + strReceived2.Length.ToString() + "\r\n" + this.rtxtMsg.Text + "\r\n";

           //}));

            string NodeID = "";
            strReceived2 = strReceived2.ToUpper();
            if (strReceived2.IndexOf("FF FF FF") > -1)
            {
                List<string> nodes = StringSplit(strReceived2);
                for (int i = 0; i < nodes.Count; i++)
                {

                    string parsing = "收<- " + Messageparsing(nodes[i], out NodeID);
                    Access.T_commLog(time, parsing, nodes[i], NodeID);
                }
            }
            else if (strReceived2.Length > 0)
                Access.T_commLog(time, "", "收<- " + strReceived2, NodeID);
            strReceived2 = "";

        }
       
        // ====================== 直接使用服务器传来的 正确数量 ======================
        static void OnClientConnected(Socket clientSocket, int count)
        {
            if (label_state111 == null || mainForm.IsDisposed) return;
            Console.WriteLine($"\n【客户端接入】{clientSocket.RemoteEndPoint}");
            mainForm.Invoke(new Action(() =>
            { 
                label_state111.Text = "连接数: " + count;
            }));
        }

        static void OnClientDisconnected(String ip, int count)
        {
            if (label_state111 == null || mainForm.IsDisposed) return;
            Console.WriteLine($"\n【客户端断开】{ip}");
            mainForm.Invoke(new Action(() =>
            {
                label_state111.Text = "连接数: " + count;
            }));
        }

        private void btn_StartListening_Click(object sender, EventArgs e)
        {
            mainForm = this;
            label_state111 = this.label_state; // 绑定界面Label

            _server = new TcpServer();
            _server.OnDataReceived += OnClientDataReceived;
            _server.OnClientConnected += OnClientConnected;
            _server.OnClientDisconnected += OnClientDisconnected;


            string listenIP = comboBox_IP.Text;// "0.0.0.0";  // 0.0.0.0 = 所有网卡都可以连接
            int listenPort = int.Parse(textBox_port.Text.Trim());        // 自定义端口

            // 启动服务器（传入IP和端口）
            _ = _server.StartServer(listenIP, listenPort);

            btn_StartListening.Enabled = false;    //设置启动监听按钮启用状态
            btn_StopListening.Enabled = true;      //设置停止监听按钮启用状态           
        }


        private void btn_StopListening_Click(object sender, EventArgs e)
        {
            _server.StopServer();
            btn_StartListening.Enabled = true ;    //设置启动监听按钮启用状态
            btn_StopListening.Enabled = false;      //设置停止监听按钮启用状态
        }

        private void button12_Click(object sender, EventArgs e)
        {
            lock (_server.Clients) _clientList = new List<Socket>(_server.Clients.Keys);
            Console.WriteLine("\n===== 在线客户端 =====");
            for (int i = 0; i < _clientList.Count; i++)
                Console.WriteLine($"{i} → {_clientList[i].RemoteEndPoint}");
            Console.WriteLine("======================\n");

            string msg = "AFSDFSAF";
            _ = _server.Broadcast($"[广播] {msg}");
            Console.WriteLine($"[已广播] {msg}");
        }
    }
}
