// Finds surfaces that lie in the same plane, facing the same way, on top of each other: they flicker in the game.
// Reads triangles (int material, int double-sided, 9 floats each) from a file; prints overlapping area by pair of materials.
#include <cstdio>
#include <cstdlib>
#include <cmath>
#include <vector>
#include <map>
#include <array>
#include <functional>
#include <unordered_map>
#include <algorithm>
using namespace std; typedef double D; struct V { D x, y, z; }; static V op(V a, V b) { return {a.x-b.x, a.y-b.y, a.z-b.z}; } static V cr(V a, V b) { return {a.y*b.z-a.z*b.y, a.z*b.x-a.x*b.z, a.x*b.y-a.y*b.x}; } static D dt(V a, V b) { return a.x*b.x+a.y*b.y+a.z*b.z; }
struct T { int m, ds; V p[3], n; D a; float lo[3], hi[3]; }; struct P2 { D x, y; };
static D clip(const T& A, const T& B) { V u = op(A.p[1], A.p[0]); D l = sqrt(dt(u,u)); u = {u.x/l,u.y/l,u.z/l}; V v = cr(A.n, u); auto pr = [&](V q) { V r = op(q, A.p[0]); return P2{dt(r,u), dt(r,v)}; };
  vector<P2> s = {pr(B.p[0]), pr(B.p[1]), pr(B.p[2])}; P2 t[3] = {pr(A.p[0]), pr(A.p[1]), pr(A.p[2])};
  for (int i = 0; i < 3 && s.size(); i++) { P2 a = t[i], b = t[(i+1)%3]; auto sd = [&](P2 q) { return (b.x-a.x)*(q.y-a.y)-(b.y-a.y)*(q.x-a.x); }; vector<P2> o; for (size_t k = 0; k < s.size(); k++) { P2 c = s[k], d = s[(k+1)%s.size()]; D e = sd(c), f = sd(d); if (e >= 0) o.push_back(c); if ((e >= 0) != (f >= 0)) { D w = e/(e-f); o.push_back({c.x+(d.x-c.x)*w, c.y+(d.y-c.y)*w}); } } s = o; }
  D ar = 0; for (size_t k = 0; k < s.size(); k++) { P2 c = s[k], d = s[(k+1)%s.size()]; ar += c.x*d.y-d.x*c.y; } return fabs(ar)/2; }
int main(int c, char** a) { D th = atof(a[2]), CELL = 6; FILE* f = fopen(a[1], "rb"); vector<T> ts; struct { int m, ds; float v[9]; } r; while (fread(&r, sizeof r, 1, f) == 1) { T t; t.m = r.m; t.ds = r.ds; for (int i = 0; i < 3; i++) t.p[i] = {r.v[i*3], r.v[i*3+1], r.v[i*3+2]}; V n = cr(op(t.p[1],t.p[0]), op(t.p[2],t.p[0])); D l = sqrt(dt(n,n)); if (!(l > 1e-3)) continue; t.n = {n.x/l,n.y/l,n.z/l}; t.a = l/2; for (int k = 0; k < 3; k++) { t.lo[k] = min(min(r.v[k], r.v[3+k]), r.v[6+k]) - th; t.hi[k] = max(max(r.v[k], r.v[3+k]), r.v[6+k]) + th; } ts.push_back(t); }
  unordered_map<long long, vector<int>> g; auto key = [](int x, int y, int z) { return ((long long)(x+40000) << 40) | ((long long)(y+4000) << 20 ) | (long long)(z+40000); };
  for (int i = 0; i < (int)ts.size(); i++) { T& t = ts[i]; int x0 = floor(t.lo[0]/CELL), x1 = floor(t.hi[0]/CELL), y0 = floor(t.lo[1]/CELL), y1 = floor(t.hi[1]/CELL), z0 = floor(t.lo[2]/CELL), z1 = floor(t.hi[2]/CELL); if ((D)(x1-x0+1)*(y1-y0+1)*(z1-z0+1) > 60000) continue;
    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) { V q = {(x+.5)*CELL, (y+.5)*CELL, (z+.5)*CELL}; if (fabs(dt(op(q, t.p[0]), t.n)) > CELL*.87+th) continue; g[key(x,y,z)].push_back(i); } }
  struct S { D ar = 0; int n = 0; vector<pair<D,int>> ex; }; map<pair<int,int>, S> out; vector<pair<D,array<int,2>>> dummy;
  for (auto& kv : g) { auto& L = kv.second; long long K = kv.first; int cx = (int)(K >> 40)-40000, cy = (int)((K >> 20) & 0xFFFFF)-4000, cz = (int)(K & 0xFFFFF)-40000;
    for (size_t i = 0; i < L.size(); i++) for (size_t j = i+1; j < L.size(); j++) { T& A = ts[L[i]]; T& B = ts[L[j]]; D d = dt(A.n, B.n); if (fabs(d) < .9998) continue; if (d < 0 && !(A.ds || B.ds)) continue; bool no = false; for (int k = 0; k < 3; k++) if (A.lo[k] > B.hi[k] || B.lo[k] > A.hi[k]) no = true; if (no) continue;
      D h = max(max(fabs(dt(op(B.p[0],A.p[0]),A.n)), fabs(dt(op(B.p[1],A.p[0]),A.n))), fabs(dt(op(B.p[2],A.p[0]),A.n))); if (h > th) continue; 
      int ox = floor(max(A.lo[0],B.lo[0])/CELL), oy = floor(max(A.lo[1],B.lo[1])/CELL), oz = floor(max(A.lo[2],B.lo[2])/CELL); (void)ox; 
      // (a pair meets in several cells: count it in the first of them both are in)
      bool first = true; for (int x = ox; x <= cx && first; x++) for (int y = oy; y <= cy && first; y++) for (int z = oz; z <= cz && first; z++) { if (x == cx && y == cy && z == cz) break; auto it = g.find(key(x,y,z)); if (it == g.end()) continue; auto& Q = it->second; if (binary_search(Q.begin(), Q.end(), L[i]) && binary_search(Q.begin(), Q.end(), L[j])) first = false; } if (!first) continue;
      D ar = clip(A, B); if (ar < .02) continue; auto k = minmax(A.m, B.m); S& s = out[{k.first,k.second}]; s.ar += ar; s.n++; s.ex.push_back({ar, L[i]}); } }
  for (auto& o : out) { auto& e = o.second.ex; size_t m = min<size_t>(3, e.size()); partial_sort(e.begin(), e.begin()+m, e.end(), greater<>()); printf("%d %d %.1f %d", o.first.first, o.first.second, o.second.ar, o.second.n); for (size_t i = 0; i < m; i++) { T& t = ts[e[i].second]; printf(" %.1f,%.1f,%.1f,%.1f,%.1f,%.1f,%.1f", e[i].first, (t.p[0].x+t.p[1].x+t.p[2].x)/3, (t.p[0].y+t.p[1].y+t.p[2].y)/3, (t.p[0].z+t.p[1].z+t.p[2].z)/3, t.n.x, t.n.y, t.n.z); } printf("\n"); } }
