using System;
using System.Collections.Generic;
using System.Linq;
namespace MaritimeLegend.Domain {
    [Serializable] public class Appearance { public string portraitV2=""; public int characterV2,equipmentMask,wardrobeIndex,clothingColor,headwear,capeStyle,accessoryStyle; public int baseId,skinId,hairId,hairColor,outfitId,primaryColor,secondaryColor; public int[] accessoryIds=new int[0]; }
}
