// Build two view-dependent mesh levels from the fine specimen trees.
// Node + meshoptimizer 1.0.1 (MIT); use NODE_PATH for a local, isolated install.
// node canopy.cjs <Art/Fine> <output> [--check]
const { MeshoptSimplifier:S }=require("meshoptimizer");
const fs=require("node:fs"), path=require("node:path");
const [source,out,mode]=process.argv.slice(2);
async function run(){
  await S.ready;
  for(const id of ["D02","D06"]){
    const src=fs.readFileSync(path.join(source,id+".bytes"));
    if(src.toString("ascii",0,4)!=="F3D2" || src.readUInt32LE(12)!==0) throw Error(id);
    const n=src.readUInt32LE(4), m=src.readUInt32LE(8);
    const v=new Float32Array(src.buffer,src.byteOffset+16,8*n);
    const tri=new Uint32Array(src.buffer,src.byteOffset+16+32*n,m);
    for(const [key,limit] of [["Hill",1400],["Glen",7200]]){
      const [ix,error]=S.simplifyWithAttributes(tri,v,8,v,8,[0,0,0,.038,.038,.038,.065,.065],null,3*limit,.32,["Prune","Permissive"]);
      const [remap,count]=S.compactMesh(ix);
      if(count>=65536 || !count) throw Error("bad count: "+count);
      const buf=Buffer.alloc(16+32*count+2*ix.length);
      buf.write("F3D1");buf.writeUInt32LE(count,4);buf.writeUInt32LE(ix.length,8);
      for(let j=0;j<remap.length;j++){
        if(remap[j]!==0xffffffff) src.copy(buf,16+32*remap[j],16+32*j,48+32*j);
      }
      ix.forEach((vertex,k)=>buf.writeUInt16LE(vertex,16+32*count+k*2));
      const file=path.join(out,id+key+".bytes");
      if(mode!=="--check") fs.writeFileSync(file,buf);
      if(!fs.readFileSync(file).equals(buf)) throw Error("mismatch "+file);
      console.log(id,key,"vertices",count,"faces",ix.length/3,"error",error);
    }
  }
}
run().catch(e=>{console.error(e);process.exitCode=1});
