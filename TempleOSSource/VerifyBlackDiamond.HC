// Official TempleOS 5.030; run after BlackDiamond exits.
Seed(1);Init;
MemCpy(obj_x,obj_saved_x,sizeof(obj_x));
MemCpy(obj_y,obj_saved_y,sizeof(obj_y));
x=330;y=200;scrn_top_y=100;penalty=0;best_score=9999;game_over=FALSE;
CDC *portdc=DCNew(640,472);
DCFill(portdc,WHITE);DrawIt(Fs,portdc);portdc->body;
// Read body pointer from console, QMP pmemsave 640*472 bytes.
// Rotation primitive:
DCDel(portdc);portdc=DCNew(48,38);DCFill(portdc);
Sprite3ZB(portdc,24,32,0,imgs[3],0.2);portdc->body;
// QMP pmemsave 48*38 bytes.
DCFill(portdc);portdc->flags|=DCF_SYMMETRY+DCF_TRANSFORMATION+DCF_JUST_MIRROR;
DCSymmetrySet(portdc,24,0,24,1);
Sprite3ZB(portdc,24,32,0,imgs[3],-0.3);
// QMP pmemsave same 48*38 body.
