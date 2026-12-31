using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    // Local metres; standing in the courtyard looking towards the road is -Z.
    // All parts of a court are batched by material, including the capped towers.
    internal static class Bailey
    {
        static readonly Vector3 Up = Vector3.up;
        static readonly Vector3 X = Vector3.right;
        static readonly Vector3 Z = Vector3.forward;
        const float GateZ = -11;
        const float Spring = 1.88f;
        const float Span = 1.65f;

        sealed class Batch
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<Color32> colors = new();
            readonly List<int> indices = new();
            readonly float tile;
            public Batch(float metres) => tile = metres;

            // a, b, c, d: bottom left, top left, top right, bottom right when
            // viewed from the outside. Offset follows the arc length of the wall.
            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                float tint, float offset = 0, float foot = 1)
            {
                int i = vertices.Count;
                float s = offset / tile, t = (offset + Vector3.Distance(a,d)) / tile;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uv.Add(new Vector2(s,0)); uv.Add(new Vector2(s,Vector3.Distance(a,b)/tile));
                uv.Add(new Vector2(t,Vector3.Distance(c,d)/tile)); uv.Add(new Vector2(t,0));
                var top = new Color(tint,tint,tint,1);
                var baseTint = new Color(tint*foot,tint*foot,tint*foot,1);
                colors.Add(baseTint); colors.Add(top); colors.Add(top); colors.Add(baseTint);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i+2); indices.Add(i+3); indices.Add(i);
            }

            // Project the eave and the fall separately: slate courses stay
            // horizontal and do not taper into a fan as the hips converge.
            public void Pitch(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Face(a,b,c,d,1);
                var along = (d-a).normalized;
                var rise = (b+c-a-d)*.5f;
                uv[uv.Count-3] = new Vector2(Vector3.Dot(b-a,along),rise.magnitude)/tile;
                uv[uv.Count-2] = new Vector2(Vector3.Dot(c-a,along),rise.magnitude)/tile;
            }

            // Front outer left/right to rear inner left/right. Adjacent wall
            // sections share both arrises, even at the turns in the curtain.
            public void Course(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                float bottom, float height, float tint, float offset, bool close, float foot = 1)
            {
                a += bottom*Up; b += bottom*Up; c += bottom*Up; d += bottom*Up;
                Vector3 h = Up * (height-bottom);
                Face(a,a+h,b+h,b,tint,offset,foot);
                Face(d,d+h,c+h,c,tint*.9f,offset,foot);
                Face(a+h,c+h,d+h,b+h,tint,offset);
                if (!close) return;
                Face(c,c+h,a+h,a,tint*.94f);
                Face(b,b+h,d+h,d,tint*.94f);
                Face(a,b,d,c,tint*.69f);
            }

            public void Block(Vector3 start, Vector3 end, float width, float bottom, float top,
                float tint = 1, float offset = 0)
            {
                Vector3 n = Vector3.Cross(Up,(end-start).normalized) * (width*.5f);
                Course(start+n,end+n,start-n,end-n,bottom,top,tint,offset,true);
            }

            public void ClothWeights(float mast,float width)
            {
                for(int i=0;i<vertices.Count;i++){
                    var col=colors[i];
                    col.a=(byte)(255*Mathf.Clamp01((vertices[i].x-mast)/width));
                    colors[i]=col;
                }
            }
            public void Finish(Transform root, string name, Material material)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetColors(colors);
                mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                var go = new GameObject(name);
                go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        static Vector3 Ring(float a) => X * Mathf.Sin(a) - Z * Mathf.Cos(a);
        internal static Vector3 Rim(float angle)
        {
            var n = Ring(angle);
            float wear = Mathf.Sin(angle*5)*.32f + Mathf.Sin(angle*3+.7f)*.44f;
            return new Vector3(n.x*(14+wear),0,n.z*(11+wear));
        }

        static void Curtain(Batch s, int grade)
        {
            const int segments = 72;
            const float start = .166f;
            float Arc(int i) => Mathf.Lerp(start, 2*Mathf.PI-start, i/(float)segments);
            // Preserve the original broken parapet, then rebuild the wall walk
            // and widen its footing without moving the arch off the approach.
            bool restored = grade > 1;
            float walk = grade == 1 ? 2.6f : grade == 2 ? 3.13f : 3.58f;
            float half = grade == 1 ? .46f : grade == 2 ? .61f : .76f;
            float distance = 0;
            for (int i=0; i<segments; ++i)
            {
                float u = Arc(i), v = Arc(i+1);
                Vector3 a = Rim(u), b = Rim(v), na = Ring(u), nb = Ring(v);
                void Band(float outside,float inside,float low,float high,float shade,float foot=1)
                    => s.Course(a+outside*na,b+outside*nb,a-inside*na,b-inside*nb,
                        low,high,shade,distance,false,foot);
                Band(half,half,-.9f,walk-.16f,.91f,.54f);
                Band(half+.15f,half+.08f,-.9f,.56f,.75f,.55f);
                float tint = .89f + .085f*Mathf.Sin(i*15.23f);
                Band(half+.075f,half+.055f,walk-.175f,walk+.025f*Mathf.Cos(i*7),tint);
                if (restored)
                {
                    Band(half+.09f,half,walk-.55f,walk-.35f,.79f);
                    Band(half+.04f,.06f,walk-.04f,walk+.38f,.95f);
                    if (grade==3)
                        Band(half+.13f,half,.57f,.82f,1);
                }
                if (i%8==4)
                {
                    var mid = (a+b)*.5f; var along = (b-a).normalized;
                    var outer = mid + half*Ring((u+v)*.5f);
                    s.Block(outer-along*.38f,outer+along*.38f,.72f,-.9f,walk-.54f,.87f);
                    s.Block(outer-along*.42f,outer+along*.42f,.78f,walk-.54f,walk-.4f,.95f);
                }
                if (restored ? i%2==0 : i%6==2 || i%13==1)
                {
                    float top = walk + (restored ? (grade==3 ? 1.2f : 1f) : .45f+.08f*Mathf.Cos(i));
                    var edge = (half-.28f)*na;
                    var end = (half-.28f)*nb;
                    s.Block(a+edge,b+end,restored ? .67f : .5f,walk+(restored ? .35f : -.09f),top,.95f,distance);
                    if (grade==3) s.Block(a+edge,b+end,.76f,top-.03f,top+.11f,1,distance);
                }
                distance += (b-a).magnitude;
            }
        }

        static float Pinnacle(float h, float r) => h+.44f+1.98f*r;

        // Turn a small metal bead and taper on the tip of each slate cap.
        static void Finial(Batch brass, Vector3 peak)
        {
            const int sides = 10;
            for (int i=0; i<sides; ++i)
            {
                var a=Ring(2*Mathf.PI*i/sides);
                var b=Ring(2*Mathf.PI*(i+1)/sides);
                void Turn(float bottom,float r0,float top,float r1)
                    => brass.Face(peak+a*r0+Up*bottom,peak+a*r1+Up*top,
                                  peak+b*r1+Up*top,peak+b*r0+Up*bottom,1);
                Turn(-.26f,.21f,.015f,.09f);
                Turn(.015f,.09f,.14f,.16f);
                Turn(.14f,.16f,.28f,.074f);
                Turn(.28f,.074f,.64f,.007f);
            }
        }

        static void Turret(Batch s, Vector3 p, float r, float h, Batch roof=null, Batch brass=null)
        {
            const int count = 24;
            float step = 2*Mathf.PI/count;
            Vector3 tip = p+Up*Pinnacle(h,r);
            if (roof!=null) Finial(brass,tip);
            for (int i=0;i<count;++i)
            {
                Vector3 a = Ring(i*step), b = Ring((i+1)*step);
                float u = i*step*r;
                s.Face(p+a*r-.9f*Up,p+a*r+h*Up,p+b*r+h*Up,p+b*r-.9f*Up,.96f,u,.49f);
                // Raised string course under the parapet, inboard walkway.
                s.Course(p+a*(r+.11f),p+b*(r+.11f),p+a*(r-.18f),p+b*(r-.18f),
                    h-.48f,h-.24f,.8f,u,false);
                s.Course(p+a*(r+.06f),p+b*(r+.06f),p+a*(r-.5f),p+b*(r-.5f),
                    h-.24f,h+.43f,.95f,u,false);
                s.Face(p+a*(r-.45f)+h*Up,p+a*.02f+h*Up,p+b*.02f+h*Up,p+b*(r-.45f)+h*Up,.7f,u);
                if (roof!=null)
                {
                    // A flared slate skirt casts a shadow over the corbelled head.
                    float eave = h+.44f;
                    Vector3 Eaves(Vector3 dir) => p+dir*(r+.32f)+Up*eave;
                    Vector3 Hip(Vector3 dir) => p+dir*(r*.83f)+Up*(eave+.34f*r);
                    roof.Pitch(Eaves(a),Hip(a),Hip(b),Eaves(b));
                    roof.Pitch(Hip(a),tip+a*.048f,tip+b*.048f,Hip(b));
                    roof.Course(p+a*(r+.32f),p+b*(r+.32f),p+a*r,p+b*r,eave-.13f,eave,.65f,u,true);
                    // Projecting stone brackets with recesses and a trim course.
                    s.Course(p+a*(r+.23f),p+b*(r+.23f),p+a*r,p+b*r,h+.16f,h+.36f,1,u,false);
                    s.Course(p+a*(r+.10f),p+b*(r+.10f),p+a*r,p+b*r,.78f,.97f,.83f,u,false);
                    var tangent=(b-a).normalized;
                    var centre=p+(a+b)*(.5f*r);
                    if (i%2==0)
                    {
                        var across=tangent*.14f;
                        s.Block(centre-across,centre+across,.56f,h-.92f,h-.43f,1);
                        s.Block(centre-across,centre+across,.38f,h-1.1f,h-.92f,.82f);
                    }
                    else
                    {
                        var hatch=Up*(h-.15f);
                        var face=centre+(a+b)*.04f;
                        s.Face(face-.11f*tangent+hatch,face-.11f*tangent+hatch+Up*.24f,
                               face+.11f*tangent+hatch+Up*.24f,face+.11f*tangent+hatch,.13f);
                    }
                }
                else if (i%3==0)
                {
                    var end = Ring((i+1.6f)*step);
                    s.Course(p+a*(r+.06f),p+end*(r+.06f),p+a*(r-.51f),p+end*(r-.51f),
                        h+.425f,h+1.13f,.98f,u,true);
                }
                if (i%6==0)
                {
                    var mid = p+(a+b)*(.5f*r);
                    var side = (b-a).normalized*.09f;
                    var front = mid + (a+b)*.013f;
                    void Slit(float y)
                        => s.Face(front-side+Up*y,front-side+Up*(y+.88f),
                                  front+side+Up*(y+.88f),front+side+Up*y,.16f);
                    Slit(1.92f);
                    if (h>5) Slit(h-1.87f);
                }
            }
        }

        // Opening and its dressed stone band are real depth, not a door decal.
        static void Gate(Batch s, Batch wood, int grade)
        {
            Vector3 at = Z*GateZ;
            foreach(int side in new[] {-1,1})
            {
                var jamb = at + X*(side*Span);
                s.Block(jamb,at+X*(side*2.73f),2.55f,-.9f,4.04f,.94f);
                for (int i=0; i<5; ++i)
                {
                    var front = jamb-Z*1.3f;
                    s.Block(front,front+side*X*(i%2==1?.42f:.56f),.31f,
                        i*Spring/5-.018f,(i+1)*Spring/5,.97f,.38f*i);
                }
                // Pair of inward-opening plank doors; one leaf is further ajar.
                Vector3 hinge = jamb-X*(side*.07f)-Z*.62f;
                Vector3 across = new Vector3(side<0?.41f:-.22f,0,1).normalized;
                for(int j=0;j<8;++j)
                {
                    float t = (j+.5f)/8;
                    float y = Spring + 1.13f*Mathf.Sqrt(1-(1-t)*(1-t));
                    wood.Block(hinge+across*(j*.2f),hinge+across*((j+1)*.2f-.008f),
                        .12f,.04f,y,.78f+.11f*Mathf.Cos(8*j),j*.2f);
                }
                for(int j=0;j<2;++j)
                    wood.Block(hinge,hinge+across*1.6f,.19f,.39f+j*1.25f,.54f+j*1.25f,.5f);
            }

            const int n = 13;
            Vector3 Arch(int i, float extra)
            {
                float a = Mathf.PI * i/n;
                return at - Z*1.275f - X*((Span+extra)*Mathf.Cos(a))
                    + Up*(Spring+(1.22f+extra)*Mathf.Sin(a));
            }
            for(int i=0;i<n;++i)
            {
                Vector3 a = Arch(i,0), b = Arch(i+1,0), depth = Z*2.55f;
                Vector3 c = new Vector3(a.x,4.04f,a.z), d = new Vector3(b.x,4.04f,b.z);
                s.Face(a,c,d,b,.93f,a.x);
                s.Face(b+depth,d+depth,c+depth,a+depth,.9f,a.x);
                s.Face(a,b,b+depth,a+depth,.53f);
                s.Face(c,c+depth,d+depth,d,.94f);
                bool key = i==n/2;
                float w = key?.63f:.44f;
                Vector3 accent = Z*(key?.23f:.15f);
                s.Face(a-accent,Arch(i,w)-accent,Arch(i+1,w)-accent,b-accent,
                    i%2==0?.99f:.84f,i*.45f);
                s.Face(a-accent,b-accent,b,a,.75f);
                s.Face(Arch(i,w),Arch(i+1,w),Arch(i+1,w)-accent,Arch(i,w)-accent,.93f);
            }
            s.Block(at-X*2.82f,at+X*2.82f,2.72f,4.03f,4.24f,.89f);
            s.Block(at-X*2.76f-Z*1.05f,at+X*2.76f-Z*1.05f,.53f,4.23f,4.55f,.97f);
            if (grade>1)
            {
                s.Block(at-2.83f*X,at+2.83f*X,2.86f,4.21f,4.38f,.75f);
                for (int side=-1;side<=1;side+=2)
                {
                    var pier = at+3.37f*side*X;
                    s.Block(pier-.68f*X,pier+.68f*X,2.18f,-.9f,4.54f,.92f);
                    if (grade==2)
                    {
                        s.Block(pier-.79f*X,pier+.79f*X,2.37f,4.53f,4.78f,1);
                        s.Block(pier-.55f*X,pier+.55f*X,1.85f,4.77f,5.58f,.94f);
                    }
                }
            }
            for (int i=-2;i<=2;++i)
            {
                var p = at+X*(i*1.19f)-Z*1.05f;
                s.Block(p-.38f*X,p+.38f*X,.53f,4.54f,5.13f,.96f);
            }
        }

        static void Banner(Batch wood, Batch fabric, Vector3 p, float y, bool animated)
        {
            wood.Block(p-X*.055f,p+X*.055f,.11f,y-.08f,y+3.63f,.72f);
            Vector3 Edge(float u, float t) => p + new Vector3(
                2.55f*u, y+3.41f-u*.29f+.1f*Mathf.Sin(6*u)-t*(1.21f-.35f*u),
                .22f*Mathf.Sin(u*8.8f-.5f*t));
            for(int i=0;i<12;++i)
            {
                float a = i/12f, b = (i+1)/12f;
                fabric.Face(Edge(a,1),Edge(a,0),Edge(b,0),Edge(b,1),1);
                if (!animated) fabric.Face(Edge(b,1),Edge(b,0),Edge(a,0),Edge(a,1),1);
            }
        }

        // B01 is already turned in model space. Its top wall course fits a
        // 7.38 x 7.93 m rectangle in the -29 degree frame at width 10.3,
        // Y-scale 1.35. A central spike at 10.62 m is not the eave height.
        public static void Roof(Transform parent, Vector3 towerBase, Material slate, Material timber, Material cloth, bool flagOnly=false, Vector3? summit=null)
        {
            var root = new GameObject("Keep roof").transform;
            root.SetParent(parent,false);
            root.position = towerBase;
            var shingles = new Batch(3.65f);
            var beams = new Batch(1.8f);
            var banner = new Batch(1);
            var turn = Quaternion.Euler(0,-29,0);
            Vector3 mid = turn * new Vector3(.19f,0,-.15f);
            const float eave = 8.29f, ridge = 12.03f;
            // The new keeps have different ridgelines; the staff must meet
            // the real summit in world coordinates rather than hover at 12 m.
            if(summit.HasValue) root.position=summit.Value-mid-Up*ridge;
            Vector3 Corner(int i, float w, float d) => mid + turn *
                new Vector3(i==1 || i==2 ? w : -w, 0, i>=2 ? d : -d);

            if(!flagOnly)
            for(int i=0;i<4;i++)
            {
                int j = (i+1)%4;
                Vector3 a = Corner(i,4.18f,4.59f), b = Corner(j,4.18f,4.59f);
                Vector3 topA = Corner(i,.105f,.92f)+Up*ridge;
                Vector3 topB = Corner(j,.105f,.92f)+Up*ridge;
                shingles.Pitch(a+eave*Up,topA,topB,b+eave*Up);
                beams.Course(a,b,Corner(i,3.25f,3.55f),Corner(j,3.25f,3.55f),
                    eave-.24f,eave,.76f,0,true);
                beams.Course(Corner(i,3.74f,4.03f),Corner(j,3.74f,4.03f),
                    Corner(i,3.05f,3.38f),Corner(j,3.05f,3.38f),7.68f,8.09f,.62f,0,true);
                // Folded cappings run up the hip to the ridge.
                Vector3 low = a+Up*eave;
                var cross = Vector3.Cross(Up,topA-low).normalized*.128f;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 edge = cross*side + Up*.023f;
                    Vector3 nose = low+Up*.156f, head = topA+Up*.156f;
                    if (side>0) shingles.Face(nose,head,topA+edge,low+edge,.84f);
                    else shingles.Face(low+edge,topA+edge,head,nose,.84f);
                }
                // Projecting ends of the timber rafters beneath the eaves.
                for(int k=1;k<=7;k++)
                {
                    var tail = Vector3.Lerp(a,b,k/8f);
                    beams.Block(Vector3.Lerp(mid,tail,.76f),tail,.17f,7.88f,8.08f,.81f);
                }
            }
            var along = turn*Z;
            shingles.Block(mid-along*1.04f,mid+along*1.04f,.35f,ridge-.03f,ridge+.24f,.87f);
            beams.Block(mid-X*.1f,mid+X*.1f,.2f,ridge-(flagOnly ? 4f : .3f),ridge+4.73f,.92f);
            beams.Block(mid-X*.18f,mid+X*.18f,.36f,ridge+4.56f,ridge+4.88f,1);
            // Two tapering tails share the same folds until the swallow cut.
            Vector3 Fold(float u,float t)
            {
                float tip = Mathf.Max(0,1-Mathf.Abs(t-.5f)*2);
                float fly = u * (1-.30f*tip);
                return mid + new Vector3(fly*4.86f,
                    ridge+4.41f-.52f*fly+.15f*Mathf.Sin(fly*7)-t*(1.98f-.31f*fly),
                    .37f*Mathf.Sin(fly*9-.6f*t)*Mathf.Min(fly*4,1));
            }
            for(int i=0;i<20;i++)
            for(int j=0;j<2;j++)
            {
                float u=i/20f, v=(i+1)/20f, t=j*.5f;
                var a=Fold(u,t+.5f); var b=Fold(u,t);
                var c=Fold(v,t); var d=Fold(v,t+.5f);
                banner.Face(a,b,c,d,1);
                if (!flagOnly) banner.Face(d,c,b,a,1);
            }
            if (!flagOnly) shingles.Finish(root,"Keep hip roof",slate);
            beams.Finish(root,"Keep rafters and standard",timber);
            if(flagOnly) banner.ClothWeights(mid.x,4.86f);
            banner.Finish(root,"House colours",cloth);
        }

        public static void Build(Transform parent, Vector3 origin, Material stone, Material timber,
                                 Material cloth, int grade=1, Material slate=null, Material brass=null)
        {
            var root = new GameObject("Bailey "+grade).transform;
            root.SetParent(parent,false);
            root.position = origin;
            var masonry = new Batch(2.5f);
            var wood = new Batch(1.8f);
            var banners = new Batch(1);
            var roof = grade==3 ? new Batch(2.4f) : null;
            var gilt = grade==3 ? new Batch(1) : null;
            Curtain(masonry,grade);
            Gate(masonry,wood,grade);
            // The same garrison standard moves from the parapet to the spire.
            var east = Rim(grade==3 ? 1.27f : 1.01f);
            float staff;
            if (grade==1)
            {
                Turret(masonry,east,2.04f,4.36f);
                Turret(masonry,Rim(4.57f),1.8f,3.97f);
                staff=4.36f;
            }
            else
            {
                bool crown = grade==3;
                float r = crown ? 2.15f : 2.04f;
                float h = crown ? 5.84f : 5.1f;
                Turret(masonry,east,r,h,roof,gilt);
                Turret(masonry,Rim(4.57f),r,h,roof,gilt);
                foreach (int side in new[] {-1,1})
                {
                    Turret(masonry,Rim(side*2.38f),1.71f,crown ? 5.6f : 4.6f);
                    if (crown)
                        Turret(masonry,new Vector3(5.04f*side,0,GateZ+.48f),1.38f,4.87f,roof,gilt);
                }
                staff = crown ? Pinnacle(h,r) : h;
            }
            Banner(wood,banners,east,staff,cloth.GetFloat("_Detail")>1);
            masonry.Finish(root,"Limestone curtain & gate",stone);
            wood.Finish(root,"Bailey joinery",timber);
            roof?.Finish(root,"Watchtower spires",slate);
            gilt?.Finish(root,"Watchtower finials",brass);
            if(cloth.GetFloat("_Detail")>1) banners.ClothWeights(east.x,2.55f);
            banners.Finish(root,"Garrison pennon",cloth);
        }
    }
}
