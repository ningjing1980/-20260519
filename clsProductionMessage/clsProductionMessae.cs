using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace clsProductionMessage
{
    public class productionmessage
    {

        /// <summary>
        /// 生成主节点报文
        /// </summary>
        /// <param name="MastID">主节点ID</param>
        /// <param name="childnode">子节点列表</param>
        /// <returns></returns>
        public static byte[] MasterNode(string MastID,List<string> childnode,string version)
        {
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
            WriteBuffer[index++] = 0x01;  //7

            //WriteBuffer[index++] = 0x80;  //8-13 主节点ID
            //WriteBuffer[index++] = 0x00;  //              

            if (MastID.Length == 4)
            {
                hexString = MastID.Substring(0, 2);
                number = Convert.ToInt32(hexString, 16); // 转换为整数
                WriteBuffer[index++] = (byte)number;  //8-13 主节点ID
                hexString = MastID.Substring(2, 2);
                number = Convert.ToInt32(hexString, 16); // 转换为整数
            }

            WriteBuffer[index++] = (byte)number;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //13

            WriteBuffer[index++] = 0x00;  //14-19   子节点默认0
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //19

            WriteBuffer[index++] = 0x01;  //20      //硬件型号
            WriteBuffer[index++] = Convert.ToByte(version, 16); // 转换为整数 ;  //21      //软件版本

            WriteBuffer[index++] = 0xEE;  //22 EE 设置主节点

            WriteBuffer[index++] = 0x01;  //23 传感器类型
            WriteBuffer[index++] = 0x00;  //传感器序号
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x01;  // 下位机返回传感器类型
            WriteBuffer[index++] = 0x00;  //传感器序号
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x00;  //成功标识
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x00;  //23
            WriteBuffer[index++] = 0xB4;  //24  数据长度

            for(int i = 0; i < childnode.Count; i++)
            {
                //一次只能设置一个主节点ID下的子节点号
                if(childnode[i].Length==6)
                {

                    hexString = childnode[i].Substring(0, 2);             // 硬件型号(1bits)
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;

                    hexString = childnode[i].Substring(2, 2);              //子节点编号前两位         
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;

                    hexString = childnode[i].Substring(4, 2);              //子节点编号后两位
                    number = Convert.ToInt32(hexString, 16);
                    WriteBuffer[index++] = (byte)number;
                    nodecount++;
                }
            }

            for (int i = nodecount; i < 60; i++)
            {
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
            }

            byte[] crc16 = new byte[2];
            crc16 = CRCCalc(WriteBuffer, index, 3);
            WriteBuffer[index++] = crc16[1];    //低8位
            WriteBuffer[index++] = crc16[0];    //高8位

            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;

            byte[] bytes = new byte[index];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = WriteBuffer[i];
            }
            return bytes;
        }

        /// <summary>
        /// 读取主节点信息命令
        /// </summary>
        /// <param name="MastID">主节点ID</param>
        /// <param name="childnode">子节点列表</param>
        /// <returns></returns>
        public static byte[] ReadMasterNode()
        {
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
            WriteBuffer[index++] = 0x01;  //7

            WriteBuffer[index++] = 0x80;  //8-13 主节点ID
            WriteBuffer[index++] = 0x00;  //              
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //13

            WriteBuffer[index++] = 0x00;  //14-19   子节点默认0
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //19

            WriteBuffer[index++] = 0x01;  //20      //硬件型号
            WriteBuffer[index++] = 0x01;  //21      //软件版本

            WriteBuffer[index++] = 0xAE;  //22 EE 设置主节点

            WriteBuffer[index++] = 0x01;  //23 传感器类型
            WriteBuffer[index++] = 0x00;  //传感器序号
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x01;  // 下位机返回传感器类型
            WriteBuffer[index++] = 0x00;  //传感器序号
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x00;  //成功标识
            WriteBuffer[index++] = 0x00;

            WriteBuffer[index++] = 0x00;  //23
            WriteBuffer[index++] = 0xB4;  //24  数据长度

            for (int i = 0; i < 60; i++)
            {
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
            }

            byte[] crc16 = new byte[2];
            crc16 = CRCCalc(WriteBuffer, index, 3);
            WriteBuffer[index++] = crc16[1];    //低8位
            WriteBuffer[index++] = crc16[0];    //高8位

            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;

            byte[] bytes = new byte[index];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = WriteBuffer[i];
            }
            return bytes;
        }

        /// <summary>
        /// 生成子节点报文
        /// </summary>
        /// <param name="MastID">主节点ID</param>
        /// <param name="childnodet">子节点ID</param>
        /// <param name="NodeType">子节点类型</param>
        /// <param name="WakeUpTime">唤醒时间</param>
        /// <param name="sensorlist">传感器列表</param>
        /// <returns></returns>
        public static byte[] ChildNode(string MastID,string childnodet,string NodeType, string WakeUpTime,List<string> sensorlist,string workmode, string Sensorupdatatime)
        {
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

            if (MastID.Length == 4)
            {
                hexString = MastID.Substring(0, 2);
                number = Convert.ToInt32(hexString, 16); // 转换为整数
                WriteBuffer[index++] = (byte)number;  //8-13 主节点ID
                hexString = MastID.Substring(2, 2);
                number = Convert.ToInt32(hexString, 16); // 转换为整数
            }
            WriteBuffer[index++] = (byte)number;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //13

            if (childnodet.Length == 4)
            {
                hexString = childnodet.Substring(0, 2);
                number = Convert.ToInt32(hexString, 16);
                WriteBuffer[index++] = (byte)number;  //8-13 子节点ID
                hexString = childnodet.Substring(2, 2);

            }
            number = Convert.ToInt32(hexString, 16);
            WriteBuffer[index++] = (byte)number;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;

            hexString = NodeType.Substring(0, 2);  // 硬件型号(1bits)

            number = Convert.ToInt32(hexString, 16);
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = (byte)number;

            WriteBuffer[index++] = 0xED;   //ED 设置子节点

            WriteBuffer[index++] = 0x00;  //16
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //19
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18 下位机返回成功标识

            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x33;  //24  数据长度

            hexString = WakeUpTime;
            number = Convert.ToInt32(hexString, 10);

            WriteBuffer[index++] = (byte)((number >> 8) & 0xff);
            WriteBuffer[index++] = (byte)((number & 0xff));      //子节点唤醒时间


            number = Convert.ToInt32(Sensorupdatatime, 10);  ;
            WriteBuffer[index++] = (byte)((number >> 8) & 0xff);
            WriteBuffer[index++] = (byte)((number & 0xff));//子节点下每个传感器上传数据时间间隔（分钟）


            for(int i = 0; i < sensorlist.Count; i++)
            {
                hexString = sensorlist[i].Substring(0, 2); // 传感器类别(1bits)
                number = Convert.ToInt32(hexString, 16);
                WriteBuffer[index++] = (byte)number;

                hexString = sensorlist[i].Substring(2, 2);              //传感器编号         
                number = Convert.ToInt32(hexString, 16);
                WriteBuffer[index++] = (byte)((number >> 8) & 0xff);
                WriteBuffer[index++] = (byte)((number & 0xff));
                nodecount++;
            }

            for (int i = nodecount; i < 30; i++)
            {
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
            }

            WriteBuffer[index++] =Convert.ToByte(workmode.Substring(0, 2)) ; //0003  调试模式,向子节点发送所有参数            0004  生产模式,向子节点发送更改的参数，未更改的不发送。
            WriteBuffer[index++] =Convert.ToByte(workmode.Substring(2, 2)) ;


            byte[] crc16 = new byte[2];
            crc16 = CRCCalc(WriteBuffer, index, 3);

            WriteBuffer[index++] = crc16[1];    //低8位
            WriteBuffer[index++] = crc16[0];    //高8位

            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;

            byte[] bytes = new byte[index];
            for(int i = 0; i < bytes.Length;i++)
            {
                bytes[i] = WriteBuffer[i];
            }
            return bytes;

        }


        /// <summary>
        /// 获取子节点信息
        /// </summary>
        /// <param name="MastID">主节点ID</param>
        /// <param name="childnodet">子节点ID</param>
        /// <param name="NodeType">子节点类型</param>
        /// <param name="WakeUpTime">唤醒时间</param>
        /// <param name="sensorlist">传感器列表</param>
        /// <returns></returns>
        public static byte[] ReadChildNode(string MastID, string childnode)
        {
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

          
            WriteBuffer[index++] =0;  //8-13 主节点ID         
            WriteBuffer[index++] = 0;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //13

            if (childnode.Length == 4)
            {
                hexString = childnode.Substring(0, 2);
                number = Convert.ToInt32(hexString, 16);
                WriteBuffer[index++] = (byte)number;  //8-13 子节点ID
                hexString = childnode.Substring(2, 2);

            }
            number = Convert.ToInt32(hexString, 16);
            WriteBuffer[index++] = (byte)number;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;


         
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0;

            WriteBuffer[index++] = 0xAD;   //ED 设置子节点

            WriteBuffer[index++] = 0x00;  //16
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //19
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18 下位机返回成功标识

            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x33;  //24  数据长度
                     
            WriteBuffer[index++] =0;
            WriteBuffer[index++] = 0;      //子节点唤醒时间
                        
            WriteBuffer[index++] = 0;
            WriteBuffer[index++] = 0;//子节点下每个传感器上传数据时间间隔（分钟）
                       
            for (int i = 0; i < 30; i++)
            {
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
            }

            WriteBuffer[index++] = 0x00; //0001仅传感器值（测厚：厚度、温度、电量；震动：0000(无)；声纹：0000(无)）  0002传感器值 + 波形
            WriteBuffer[index++] = 0x01;

            byte[] crc16 = new byte[2];
            crc16 = CRCCalc(WriteBuffer, index, 3);

            WriteBuffer[index++] = crc16[1];    //低8位
            WriteBuffer[index++] = crc16[0];    //高8位

            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;

            byte[] bytes = new byte[index];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = WriteBuffer[i];
            }
            return bytes;

        }

        /// <summary>
        /// 获取子节点信息
        /// </summary>
        /// <param name="MastID">主节点ID</param>
        /// <param name="childnodet">子节点ID</param>
        /// <param name="NodeType">子节点类型</param>
        /// <param name="WakeUpTime">唤醒时间</param>
        /// <param name="sensorlist">传感器列表</param>
        /// <returns></returns>
        public static byte[] ReadChildNodeUpcount(string MastID, string childnode)
        {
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


            WriteBuffer[index++] = 0;  //8-13 主节点ID         
            WriteBuffer[index++] = 0;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;  //13

            if (childnode.Length == 4)
            {
                hexString = childnode.Substring(0, 2);
                number = Convert.ToInt32(hexString, 16);
                WriteBuffer[index++] = (byte)number;  //8-13 子节点ID
                hexString = childnode.Substring(2, 2);

            }
            number = Convert.ToInt32(hexString, 16);
            WriteBuffer[index++] = (byte)number;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x00;



            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0;

            WriteBuffer[index++] = 0xAF;   //ED 设置子节点

            WriteBuffer[index++] = 0x00;  //16
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //19
            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18

            WriteBuffer[index++] = 0x00;  //17
            WriteBuffer[index++] = 0x00;  //18 下位机返回成功标识

            WriteBuffer[index++] = 0x00;
            WriteBuffer[index++] = 0x33;  //24  数据长度

            WriteBuffer[index++] = 0;
            WriteBuffer[index++] = 0;      //子节点唤醒时间

            WriteBuffer[index++] = 0;
            WriteBuffer[index++] = 0;//子节点下每个传感器上传数据时间间隔（分钟）

            for (int i = 0; i < 30; i++)
            {
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
                WriteBuffer[index++] = 0;
            }

            WriteBuffer[index++] = 0x00; //0001仅传感器值（测厚：厚度、温度、电量；震动：0000(无)；声纹：0000(无)）  0002传感器值 + 波形
            WriteBuffer[index++] = 0x00;

            byte[] crc16 = new byte[2];
            crc16 = CRCCalc(WriteBuffer, index, 3);

            WriteBuffer[index++] = crc16[1];    //低8位
            WriteBuffer[index++] = crc16[0];    //高8位

            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;
            WriteBuffer[index++] = 0xff;

            byte[] bytes = new byte[index];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = WriteBuffer[i];
            }
            return bytes;

        }


        private static byte[] CRCCalc(byte[] crcbuf, int len, int offset)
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
    }
}
