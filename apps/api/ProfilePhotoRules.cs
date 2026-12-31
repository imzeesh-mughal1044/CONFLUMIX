using System.Buffers.Binary;
namespace Conflumix.Api;

/// <summary>Bounded raster-container validation. SVG/HTML and arbitrary URL uploads are excluded.</summary>
public static class ProfilePhotoRules
{
    public static bool Valid(byte[] bytes,string mime)
    {
        if(bytes.Length is <32 or >5242880)return false;
        var b=bytes.AsSpan();
        if(mime=="image/png"){
            if(!b[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))return false;
            var offset=8;var image=false;var header=false;
            while(offset+12<=b.Length){
                var size=BinaryPrimitives.ReadUInt32BigEndian(b.Slice(offset,4));if(size>5242880||offset+12L+size>b.Length)return false;
                var length=(int)size;var type=b.Slice(offset+4,4);var content=b.Slice(offset+4,4+length);
                uint crc=0xffffffff;foreach(var octet in content){crc^=octet;for(var bit=0;bit<8;bit++)crc=(crc&1)!=0?(crc>>1)^0xedb88320:crc>>1;}
                if(~crc!=BinaryPrimitives.ReadUInt32BigEndian(b.Slice(offset+8+length,4)))return false;
                if(type.SequenceEqual("IHDR"u8)){if(header||offset!=8||length!=13)return false;header=true;
                    var width=BinaryPrimitives.ReadUInt32BigEndian(b.Slice(offset+8,4));var height=BinaryPrimitives.ReadUInt32BigEndian(b.Slice(offset+12,4));
                    if(width is 0 or >8192||height is 0 or >8192||(ulong)width*height>40000000)return false;}
                if(type.SequenceEqual("IDAT"u8))image|=length>0;
                if(type.SequenceEqual("IEND"u8))return header&&image&&length==0&&offset+12==b.Length;
                offset+=12+length;
            }return false;
        }
        if(mime=="image/jpeg"){
            if(b[0]!=255||b[1]!=216||b[^2]!=255||b[^1]!=217)return false;
            var offset=2;var frame=false;
            while(offset+4<b.Length){
                if(b[offset++]!=255)return false;while(offset<b.Length&&b[offset]==255)offset++;if(offset>=b.Length)return false;
                var marker=b[offset++];if(marker is 0xd8 or 0xd9)return false;
                if(offset+2>b.Length)return false;var size=BinaryPrimitives.ReadUInt16BigEndian(b.Slice(offset,2));if(size<2||offset+size>b.Length)return false;
                if(marker is 0xc0 or 0xc1 or 0xc2){if(size<8)return false;var h=BinaryPrimitives.ReadUInt16BigEndian(b.Slice(offset+3,2));var w=BinaryPrimitives.ReadUInt16BigEndian(b.Slice(offset+5,2));if(w is 0 or >8192||h is 0 or >8192||(long)w*h>40000000)return false;frame=true;}
                if(marker==0xda)return frame&&offset+size<b.Length-2;
                offset+=size;
            }return false;
        }
        if(mime=="image/webp"){
            if(!UploadFileRules.ValidContent(bytes,mime))return false;
            if(!b[..4].SequenceEqual("RIFF"u8)||!b.Slice(8,4).SequenceEqual("WEBP"u8)||BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(4,4))!=b.Length-8)return false;
            var offset=12;var image=false;
            while(offset+8<=b.Length){var size=BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(offset+4,4));if(size>5242880||offset+8L+size>b.Length)return false;
                var type=b.Slice(offset,4);if(type.SequenceEqual("VP8 "u8))image|=size>=10&&b.Slice(offset+11,3).SequenceEqual(new byte[]{157,1,42});
                if(type.SequenceEqual("VP8L"u8))image|=size>=5&&b[offset+8]==0x2f;
                // Animated profile files are intentionally excluded from the bounded raster path.
                if(type.SequenceEqual("ANIM"u8)||type.SequenceEqual("ANMF"u8))return false;
                offset+=8+(int)size+((int)size&1);
            }return image&&offset==b.Length;
        }return false;
    }
}
