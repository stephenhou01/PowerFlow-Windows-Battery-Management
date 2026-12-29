using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;

namespace PowerFlow {
// The checklist is local user data. It never changes a power setting or calls a test program.
internal sealed class TaskEntry {
    internal readonly XmlElement Node;
    internal string Id {get{return Node.GetAttribute("id");}}
    internal string Title {get{return Node.GetAttribute("title");}}
    internal string Cue {get{return Node.GetAttribute("cue");}}
    internal string[] Steps {get{return Node.SelectNodes("step").Cast<XmlNode>().Select(n=>n.InnerText).ToArray();}}
    internal string Goal {get{return Node["check"].InnerText;}}
    internal string Note {get{return Node["note"]==null?"":Node["note"].InnerText;}}
    internal bool Done {get{return Node.GetAttribute("doneAt").Length!=0;}}
    internal string Time {
        get{DateTime d;return DateTime.TryParseExact(Node.GetAttribute("doneAt"),"s",CultureInfo.InvariantCulture,DateTimeStyles.None,out d)?d.ToString("yyyy-MM-dd  HH:mm"):"";}
    }
    internal TaskEntry(XmlElement element){Node=element;}
}
internal sealed class TaskGroup {
    internal string Name,Hint;
    internal readonly List<TaskEntry> Items=new List<TaskEntry>();
    internal int Done {get{return Items.Count(x=>x.Done);}}
}
internal sealed class PowerTasks {
    internal const string FileName="PowerTasks.xml";
    internal readonly List<TaskGroup> Groups=new List<TaskGroup>();
    internal int Count {get{return Groups.Sum(g=>g.Items.Count);}}
    internal int Done {get{return Groups.Sum(g=>g.Done);}}
    internal int Pending {get{return Count-Done;}}
    internal bool Error {get;private set;}
    internal bool SaveFailed {get;private set;}
    readonly string path;
    readonly XmlDocument doc=new XmlDocument{XmlResolver=null};
    internal PowerTasks(string root){
        path=Path.Combine(root,FileName);
        try {
            bool seed=!File.Exists(path);
            using(var content=seed ? Assembly.GetExecutingAssembly().GetManifestResourceStream(FileName):File.OpenRead(path))
            using(var reader=XmlReader.Create(content,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024})){
                doc.Load(reader);
            }
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(XmlElement g in doc.SelectNodes("/powerTasks[@version='1']/group")){
                var group=new TaskGroup{Name=g.GetAttribute("name"),Hint=g.GetAttribute("hint")};
                foreach(XmlElement e in g.SelectNodes("item")){
                    var entry=new TaskEntry(e);
                    if(entry.Id==""||!ids.Add(entry.Id)||entry.Title==""||entry.Steps.Length!=3||e["check"]==null)
                        throw new InvalidDataException();
                    group.Items.Add(entry);
                }
                if(group.Items.Count<1||group.Items.Count>6)throw new InvalidDataException();
                Groups.Add(group);
            }
            if(Groups.Count!=3)throw new InvalidDataException();
            if(seed)Save();
        } catch {Groups.Clear();Error=true;}
    }
    bool Save(){
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                using(var w=XmlWriter.Create(f,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=true,CloseOutput=false}))doc.Save(w);
                f.Flush(true);
            }
            if(File.Exists(path))File.Replace(temp,path,path+".bak",true);else File.Move(temp,path);
            SaveFailed=false;return true;
        }catch{
            SaveFailed=true;
            try{if(File.Exists(temp))File.Delete(temp);}catch{}
            return false;
        }
    }
    internal bool Toggle(TaskEntry t){
        string before=t.Node.GetAttribute("doneAt");
        if(t.Done)t.Node.RemoveAttribute("doneAt");else t.Node.SetAttribute("doneAt",DateTime.Now.ToString("s",CultureInfo.InvariantCulture));
        if(Save())return true;
        if(before=="")t.Node.RemoveAttribute("doneAt");else t.Node.SetAttribute("doneAt",before);
        return false;
    }
    internal bool Note(TaskEntry t,string message){
        string old=t.Note;
        var elem=t.Node["note"];
        if(elem==null){elem=doc.CreateElement("note");t.Node.AppendChild(elem);}
        elem.InnerText=message.Trim();
        if(Save())return true;
        elem.InnerText=old;
        return false;
    }
}
internal static partial class L {
    internal static string Tasks {get{return Pick("待办","Tasks","Tâches","Tareas","タスク");}}
    internal static string TaskTitle {get{return Pick("电源优化待办","Power tasks","Suivi énergie","Tareas de energía","電源タスク");}}
    internal static string TaskHelp {get{return Pick("勾选方框完成，点标题查看步骤和记录结果","Check to finish · select a task for steps and notes","Cochez ou ouvrez la tâche pour les détails","Marca o abre una tarea para ver los pasos","チェックで完了、項目を選んで手順と結果を表示");}}
    internal static string TaskFinished {get{return Pick("已完成","Completed","Terminées","Hechas","完了");}}
    internal static string TaskDone {get{return Pick("标为完成","Mark complete","Terminer","Completar","完了にする");}}
    internal static string TaskUndo {get{return Pick("恢复待办","Reopen","Rouvrir","Reabrir","未完了に戻す");}}
    internal static string TaskNote {get{return Pick("实测记录","Test notes","Mesures","Resultados","測定記録");}}
    internal static string TaskEdit {get{return Pick("记录结果","Edit notes","Modifier","Editar","結果を記録");}}
    internal static string TaskPass {get{return Pick("检查标准","Check","Critère","Criterio","確認基準");}}
    internal static string TaskEmpty {get{return Pick("尚无记录","No notes yet","Aucune note","Sin resultados","記録なし");}}
    internal static string TaskSave {get{return Pick("保存","Save","Enregistrer","Guardar","保存");}}
    internal static string TaskCancel {get{return Pick("取消","Cancel","Annuler","Cancelar","キャンセル");}}
    internal static string TaskError {get{return Pick("待办读取失败，已保留原文件","Cannot read the list. Original kept.","Lecture impossible. Original conservé.","No se pudo leer. Original intacto.","読込失敗。元ファイルは変更されていません。");}}
}
}
