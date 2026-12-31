using System.Collections.Generic;
using UnityEngine;

namespace Fief
{
    // Local metres; standing in the courtyard looking towards the road is -Z.
    // All the cuts, stones, hinges and cloth folds share three static batches.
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
        static Vector3 Rim(float angle)
        {
            var n = Ring(angle);
            float wear = Mathf.Sin(angle*5)*.32f + Mathf.Sin(angle*3+.7f)*.44f;
            return new Vector3(n.x*(14+wear),0,n.z*(11+wear));
        }

        static void Curtain(Batch s)
        {
            const int segments = 72;
            const float start = .166f;
            float Arc(int i) => Mathf.Lerp(start, 2*Mathf.PI-start, i/(float)segments);
            float distance = 0;
            for (int i=0; i<segments; ++i)
            {
                float u = Arc(i), v = Arc(i+1);
                Vector3 a = Rim(u), b = Rim(v), na = Ring(u), nb = Ring(v);
                s.Course(a+.46f*na,b+.46f*nb,a-.46f*na,b-.46f*nb,
                    -.9f,2.44f,.91f,distance,false,.54f);
                s.Course(a+.61f*na,b+.61f*nb,a-.54f*na,b-.54f*nb,
                    -.9f,.56f,.75f,distance,false,.55f);
                float tint = .89f + .085f*Mathf.Sin(i*15.23f);
                s.Course(a+.535f*na,b+.535f*nb,a-.515f*na,b-.515f*nb,
                    2.425f,2.6f+.025f*Mathf.Cos(i*7),tint,distance,false);
                // Low shoulders and a few surviving merlons, not a full crown.
                if (i%8==4)
                {
                    var mid = (a+b)*.5f; var along = (b-a).normalized;
                    var outer = mid + .46f*Ring((u+v)*.5f);
                    s.Block(outer-along*.38f,outer+along*.38f,.72f,-.9f,2.06f,.87f);
                    s.Block(outer-along*.42f,outer+along*.42f,.78f,2.06f,2.2f,.95f);
                }
                if (i%6==2 || i%13==1)
                    s.Block(a+.18f*na,b+.18f*nb,.5f,2.51f,3.05f+.08f*Mathf.Cos(i),.95f,distance);
                distance += (b-a).magnitude;
            }
        }

        static void Turret(Batch s, Vector3 p, float r, float h)
        {
            const int count = 24;
            float step = 2*Mathf.PI/count;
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
                if (i%3==0)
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
                    s.Face(front-side+Up*1.92f,front-side+Up*2.8f,
                        front+side+Up*2.8f,front+side+Up*1.92f,.16f);
                }
            }
        }

        // Opening and its dressed stone band are real depth, not a door decal.
        static void Gate(Batch s, Batch wood)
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
        public static void Roof(Transform parent, Vector3 towerBase, Material slate, Material timber, Material cloth, bool flagOnly=false)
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

        public static void Build(Transform parent, Vector3 origin, Material stone, Material timber, Material cloth)
        {
            var root = new GameObject("Bailey").transform;
            root.SetParent(parent,false);
            root.position = origin;
            var masonry = new Batch(2.5f);
            var wood = new Batch(1.8f);
            var banners = new Batch(1);
            Curtain(masonry);
            var east = Rim(1.01f);
            Turret(masonry,east,2.04f,4.36f);
            Turret(masonry,Rim(4.57f),1.8f,3.97f);
            Gate(masonry,wood);
            Banner(wood,banners,east,4.36f,cloth.GetFloat("_Detail")>1);
            masonry.Finish(root,"Limestone curtain & gate",stone);
            wood.Finish(root,"Bailey joinery",timber);
            if(cloth.GetFloat("_Detail")>1) banners.ClothWeights(east.x,2.55f);
            banners.Finish(root,"Garrison pennon",cloth);
        }
    }
}
