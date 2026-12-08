using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using MaritimeLegend.Domain;
namespace MaritimeLegend {
public static class SaveStore {
  public const int BackupLimit=10;
  public static string TestDirectory;
  public static string DirectoryPath=>TestDirectory??UserDataPaths.Saves;
  // The bool is retained for older callers; all writes and reads use the current slot.
  public static string PathFor(int slot,bool auto=false)=>Path.Combine(DirectoryPath,"slot"+slot+".json");
  static string LegacyPath(int slot)=>Path.Combine(DirectoryPath,"slot"+slot+".auto.json");
  public static bool Exists(int slot)=>File.Exists(PathFor(slot))||File.Exists(LegacyPath(slot));
  static string BackupDirectory(int slot)=>Path.Combine(DirectoryPath,"Backups","slot"+slot);
  public static string[] Backups(int slot)=>Directory.Exists(BackupDirectory(slot))?Directory.GetFiles(BackupDirectory(slot),"*.json").OrderByDescending(x=>x,StringComparer.Ordinal).ToArray():new string[0];
  static string Hash(string s){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","");}
  static GameState Read(string path,out bool unified){
    var env=JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path));
    if(env==null||env.payload==null||env.hash!=Hash(env.payload))throw new Exception("存档校验失败，请使用备份恢复");
    if(env.version>SaveContract.Version)throw new Exception("此存档来自更新版本");
    var s=JsonUtility.FromJson<GameState>(env.payload);
    if(s==null||s.version!=SaveContract.Version)throw new Exception("不支持的存档版本，原档已保留");
    unified=env.unified;return s;
  }
  static void DurableWrite(string path,string text){using(var f=new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None)){var bytes=Encoding.UTF8.GetBytes(text);f.Write(bytes,0,bytes.Length);f.Flush(true);}}
  public static void Save(GameState s,bool auto=false){
    Directory.CreateDirectory(DirectoryPath);
    string oldUtc=s.lastUtc;int oldFog=s.sailing.savedExplorationCount,oldCities=s.sailing.savedDiscoveryCount;
    try{
      s.lastUtc=DateTime.UtcNow.ToString("O");s.sailing.savedExplorationCount=SaveProgress.ExploredCount(s);s.sailing.savedDiscoveryCount=s.discovered.Count;
      string payload=JsonUtility.ToJson(s),json=JsonUtility.ToJson(new SaveEnvelope{payload=payload,hash=Hash(payload),unified=true});
      string path=PathFor(s.slot),temp=path+".tmp";
      DurableWrite(temp,json);
      if(File.Exists(path)){
        string dir=BackupDirectory(s.slot);Directory.CreateDirectory(dir);
        string backup=Path.Combine(dir,DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff")+"-"+Guid.NewGuid().ToString("N")+".json");
        // Finish and flush the previous save's backup before replacing the current file.
        using(var source=File.OpenRead(path))using(var target=new FileStream(backup+".tmp",FileMode.CreateNew,FileAccess.Write,FileShare.None)){source.CopyTo(target);target.Flush(true);}
        File.Move(backup+".tmp",backup);File.Replace(temp,path,null);
      }else File.Move(temp,path);
    }catch{s.lastUtc=oldUtc;s.sailing.savedExplorationCount=oldFog;s.sailing.savedDiscoveryCount=oldCities;throw;}
    foreach(var expired in Backups(s.slot).Skip(BackupLimit))File.Delete(expired);
  }
  public static GameState Load(int slot,bool auto=false,bool backup=false){
    if(backup){foreach(var path in Backups(slot).Concat(new[]{PathFor(slot)+".bak",LegacyPath(slot)+".bak"})){
      if(!File.Exists(path))continue;try{return Read(path,out _);}catch(ArgumentException){}catch(IOException){}catch(Exception){}
    }throw new Exception("没有可恢复的有效备份");}
    string current=PathFor(slot),legacy=LegacyPath(slot);GameState saved=null;bool unified=false;
    if(File.Exists(current))saved=Read(current,out unified);
    if(!unified&&File.Exists(legacy)){
      try{var old=Read(legacy,out _);if(saved==null||Stamp(old,legacy)>Stamp(saved,current))return old;}
      catch{if(saved==null)throw;}
    }
    return saved??throw new FileNotFoundException("没有此槽位的存档",current);
  }
  static DateTime Stamp(GameState s,string path)=>DateTime.TryParse(s.lastUtc,null,System.Globalization.DateTimeStyles.RoundtripKind,out var time)?time.ToUniversalTime():File.GetLastWriteTimeUtc(path);
}
public static class SaveProgress {
  public const int FogThreshold=300;
  public static int ExploredCount(GameState s){
    var v=s.sailing;int count=v.streamedExploration?.Count??0;
    if(v.southeastAsiaExploration?.tiles!=null)foreach(int tile in v.southeastAsiaExploration.tiles)if(tile>0)count++;
    if(v.worldExploration!=null)foreach(var chunk in v.worldExploration)foreach(byte bits in Convert.FromBase64String(chunk.bits)){int n=bits;while(n!=0){count+=n&1;n>>=1;}}
    return count;
  }
  public static bool NeedsSave(GameState s)=>s!=null&&s.sailing!=null&&(s.discovered.Count>s.sailing.savedDiscoveryCount||ExploredCount(s)-s.sailing.savedExplorationCount>=FogThreshold);
}
}
