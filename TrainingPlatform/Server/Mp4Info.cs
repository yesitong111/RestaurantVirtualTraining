using System.Buffers.Binary;
using System.Text;

// Read MP4 box boundaries rather than trusting the extension or scanning compressed data.
static class Mp4Info
{
    public static bool TryRead(Stream stream,out double seconds)
    {
        seconds=0;
        double duration=0;
        bool type=false, media=false, video=false;
        int budget=16000;
        bool Boxes(long start,long end,string parent)
        {
            Span<byte> buf=stackalloc byte[8];
            while(start<end){
                if(--budget<0 || end-start<8) return false;
                stream.Position=start;
                stream.ReadExactly(buf);
                var kind=Encoding.ASCII.GetString(buf[4..]);
                long size=BinaryPrimitives.ReadUInt32BigEndian(buf);
                if(size==1){
                    if(end-start<16) return false;
                    stream.ReadExactly(buf);
                    size=BinaryPrimitives.ReadInt64BigEndian(buf);
                } else if(size==0) size=end-start;
                var data=stream.Position;
                if(size<data-start || size>end-start) return false;
                var next=start+size;
                switch(parent,kind){
                    case ("","ftyp"): type=next-data>=8; break;
                    case ("","mdat"): media|=next-data>0; break;
                    case ("","moov"): case ("moov","trak"): case ("trak","mdia"):
                    case ("mdia","minf"): case ("minf","stbl"):
                        if(!Boxes(data,next,kind)) return false;
                        break;
                    case ("moov","mvhd"):
                        int version=stream.ReadByte();
                        if(version is not (0 or 1) || next-data<(version==1?32:20)) return false;
                        stream.Position=data+(version==1?20:12);
                        stream.ReadExactly(buf[..4]);
                        var scale=BinaryPrimitives.ReadUInt32BigEndian(buf);
                        stream.ReadExactly(buf[..(version==1?8:4)]);
                        double units=version==1?BinaryPrimitives.ReadUInt64BigEndian(buf):BinaryPrimitives.ReadUInt32BigEndian(buf);
                        if(scale==0) return false;
                        duration=units/scale;
                        break;
                    case ("stbl","stsd"):
                        if(next-data<16) return false;
                        stream.Position=data+8;
                        stream.ReadExactly(buf);
                        string codec=Encoding.ASCII.GetString(buf[4..]);
                        if(codec is "avc1" or "avc3") video=true;
                        else if(codec is not ("mp4a" or "tmcd" or "tx3g" or "mett" or "mebx")) return false;
                        break;
                }
                start=next;
            }
            return true;
        }
        if(!Boxes(0,stream.Length,"") || !type || !media || !video || duration is <=0 or >=86400) return false;
        seconds=duration;
        return true;
    }
}
