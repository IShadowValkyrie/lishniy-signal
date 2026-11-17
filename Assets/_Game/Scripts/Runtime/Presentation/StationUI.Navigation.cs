using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Signal.Presentation
{
    public sealed partial class StationUI
    {
        private readonly Dictionary<string,Sprite> roomIcons=new Dictionary<string,Sprite>();

        private Button IconButton(VisualElement parent,string caption,string id,Action command)
        {
            var button=Button(parent,"",command);button.name=id;
            button.tooltip=Signal.Core.Localization.Text(caption);
            return button;
        }
        private void BuildRoomCornerActions(VisualElement header)
        {
            var menu=IconButton(header,"В меню","room-menu",app.ReturnToTitle);
            menu.AddToClassList("room-icon-action");
            var hamburger=new VisualElement{pickingMode=PickingMode.Ignore};hamburger.AddToClassList("menu-symbol");menu.Add(hamburger);
            for(int i=0;i<3;i++){var line=new VisualElement{pickingMode=PickingMode.Ignore};line.AddToClassList("menu-symbol-line");hamburger.Add(line);}
            var pause=IconButton(header,app.IsQuietPaused?"▶   Продолжить":"Ⅱ   Пауза","room-pause",app.TogglePause);
            pause.AddToClassList("room-icon-action");
            if(app.IsQuietPaused)Label(pause,"▶","room-resume-symbol");
            else
            {
                var symbol=new VisualElement{pickingMode=PickingMode.Ignore};symbol.AddToClassList("pause-symbol");pause.Add(symbol);
                for(int i=0;i<2;i++){var bar=new VisualElement{pickingMode=PickingMode.Ignore};bar.AddToClassList("pause-symbol-bar");symbol.Add(bar);}
            }
        }
        private void BuildRoomNavigation()
        {
            var rail=new VisualElement{name="room-dock",pickingMode=PickingMode.Ignore};screens.Add(rail);
            // Alpha bounds from the original drawings, independent of transparent export margins.
            NavigationIcon(rail,"Карта","map","Map",583,543,new Rect(58,33,480,466),76,74,()=>app.CurrentRoom.Focus("map"));
            NavigationIcon(rail,"Камера","camera","Camera",690,602,new Rect(49,120,586,390),80,54,()=>app.CurrentRoom.Focus("camera"));
            NavigationIcon(rail,"Радио","radio","Radio",560,536,new Rect(67,51,405,454),66,74,()=>app.CurrentRoom.Focus("radio"));
            NavigationIcon(rail,"Досье","journal","Dossier",424,376,new Rect(35,33,366,312),78,67,()=>app.CurrentRoom.Focus("journal"));
            NavigationIcon(rail,"Общий вид","desk","Overview",424,338,new Rect(31,46,370,246),76,51,()=>app.CurrentRoom.ReturnToDesk());
        }
        private void NavigationIcon(VisualElement rail,string caption,string focus,string asset,int width,int height,Rect bounds,float visualWidth,float visualHeight,Action command)
        {
            if(!roomIcons.TryGetValue(asset,out var sprite))
            {
                var texture=Resources.Load<Texture2D>("UI/RoomIcons/"+asset);
                if(texture==null)throw new InvalidOperationException("Missing room navigation art: "+asset);
                var rect=new Rect(bounds.x/width*texture.width,bounds.y/height*texture.height,bounds.width/width*texture.width,bounds.height/height*texture.height);
                sprite=Sprite.Create(texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name="Room navigation "+asset;roomIcons.Add(asset,sprite);
            }
            bool selected=app.CurrentRoom.CurrentFocus==focus;
            var button=IconButton(rail,caption,"room-nav-"+focus,command);button.AddToClassList("room-nav-button");
            if(selected)button.AddToClassList("room-nav-selected");
            var image=new Image{sprite=sprite,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore,tintColor=selected?new Color(1,.94f,.78f):new Color(.93f,.96f,.94f)};
            image.AddToClassList("room-nav-icon");image.style.width=visualWidth;image.style.height=visualHeight;button.Add(image);
            Label(button,caption,"room-nav-caption");
        }
        private void DisposeRoomIcons()
        {
            foreach(var sprite in roomIcons.Values)if(sprite!=null)Destroy(sprite);
            roomIcons.Clear();
        }
    }
}
