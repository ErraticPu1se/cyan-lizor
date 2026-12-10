using System;
using System.Collections.Generic;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class SharedWindowSnapshotChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Run()
        {
            var work=new Rect(20,40,1920,1040);
            var sourceRect=new Rect(220,220,600,400);
            var screen=new List<DesktopWindow> {new DesktopWindow(17,sourceRect),new DesktopWindow(18,new Rect(900,220,300,400))};
            var scratch=new List<DesktopWindow>();
            foreach(float scale in new[]{.5f,1f,1.5f,2f})
            {
                Action convert=()=>Call(typeof(WindowsDesktop),"TransformSnapshot",screen,work,scale,scratch);
                convert(); var world=DesktopCoordinates.ToWorld(sourceRect,work,scale);
                Check(scratch.Count==2 && scratch[0].Id==17 && scratch[1].Id==18 && scratch[0].Bounds==world,"Shared snapshot changed ordering or scale conversion");
                var surfaces=new DesktopSurfaces(new Rect(-2000,-1200,4000,2400)) {Mode=ClimbingMode.EdgesOnly};
                surfaces.UpdateWindows(scratch);
                var point=new Vector2(world.xMax-14,world.center.y);
                Call(typeof(WindowsDesktop),"TransformSnapshot",screen,work,scale*.75f,scratch);
                Check(((List<DesktopWindow>)Get(surfaces,"windows"))[0].Bounds==world,"Reusing conversion scratch changed another pet's surfaces");
                screen[0]=new DesktopWindow(17,new Rect(sourceRect.position+new Vector2(18,-12),sourceRect.size)); convert();
                Check(Vector2.Distance(surfaces.UpdateWindows(scratch,point,true),new Vector2(18/scale,12/scale))<.001f,"Moving shared window lost pet attachment");
                screen[0]=new DesktopWindow(17,sourceRect); convert(); surfaces.UpdateWindows(scratch);
                screen[0]=new DesktopWindow(17,new Rect(sourceRect.position,sourceRect.size+new Vector2(20,10))); convert();
                Check(Vector2.Distance(surfaces.UpdateWindows(scratch,point,true),new Vector2(20/scale,-5/scale))<.001f,"Resizing shared window lost pet attachment");
                screen[0]=new DesktopWindow(17,sourceRect); convert(); surfaces.UpdateWindows(scratch);
                screen.Clear(); convert(); surfaces.UpdateWindows(scratch,point,true);
                Check(scratch.Count==0 && surfaces.SupportLost,"Closed shared window retained attachment");
                screen.Add(new DesktopWindow(17,sourceRect)); screen.Add(new DesktopWindow(18,new Rect(900,220,300,400)));
            }
            Debug.Log("SHARED_WINDOW_SNAPSHOT_CHECKS_PASSED");
        }
    }
}
