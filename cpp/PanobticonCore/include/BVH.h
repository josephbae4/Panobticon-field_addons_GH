#pragma once
#include <vector>
#include <array>
#include <algorithm>
#include <limits>
#include <cmath>

struct Vec3 {
    double x, y, z;
    Vec3() : x(0), y(0), z(0) {}
    Vec3(double x, double y, double z) : x(x), y(y), z(z) {}
    Vec3 operator-(const Vec3& o) const { return {x-o.x, y-o.y, z-o.z}; }
    Vec3 operator+(const Vec3& o) const { return {x+o.x, y+o.y, z+o.z}; }
    Vec3 operator*(double t) const { return {x*t, y*t, z*t}; }
    double dot(const Vec3& o) const { return x*o.x + y*o.y + z*o.z; }
    Vec3 cross(const Vec3& o) const {
        return {y*o.z - z*o.y, z*o.x - x*o.z, x*o.y - y*o.x};
    }
    double length() const { return std::sqrt(x*x + y*y + z*z); }
};

struct Triangle {
    Vec3 v0, v1, v2;
    Vec3 centroid() const {
        return {(v0.x+v1.x+v2.x)/3, (v0.y+v1.y+v2.y)/3, (v0.z+v1.z+v2.z)/3};
    }
};

struct AABB {
    Vec3 mn, mx;
    AABB() : mn({1e18,1e18,1e18}), mx({-1e18,-1e18,-1e18}) {}
    void expand(const Vec3& p) {
        mn.x = std::min(mn.x, p.x); mn.y = std::min(mn.y, p.y); mn.z = std::min(mn.z, p.z);
        mx.x = std::max(mx.x, p.x); mx.y = std::max(mx.y, p.y); mx.z = std::max(mx.z, p.z);
    }
    // Slab test ray-AABB intersection
    bool intersectRay(const Vec3& ro, const Vec3& invD, double tmax) const {
        double tx1 = (mn.x - ro.x) * invD.x, tx2 = (mx.x - ro.x) * invD.x;
        double ty1 = (mn.y - ro.y) * invD.y, ty2 = (mx.y - ro.y) * invD.y;
        double tz1 = (mn.z - ro.z) * invD.z, tz2 = (mx.z - ro.z) * invD.z;
        double tmin = std::max({std::min(tx1,tx2), std::min(ty1,ty2), std::min(tz1,tz2)});
        double t    = std::min({std::max(tx1,tx2), std::max(ty1,ty2), std::max(tz1,tz2)});
        return t >= 0 && tmin <= t && tmin <= tmax;
    }
};

struct BVHNode {
    AABB box;
    int left = -1, right = -1;  // -1 = leaf
    int triStart = 0, triCount = 0;
};

class BVH {
public:
    std::vector<Triangle> tris;
    std::vector<int> triIdx;
    std::vector<BVHNode> nodes;

    void build(const double* triData, int nTri) {
        tris.resize(nTri);
        triIdx.resize(nTri);
        for (int i = 0; i < nTri; ++i) {
            const double* d = triData + i * 9;
            tris[i] = {{d[0],d[1],d[2]},{d[3],d[4],d[5]},{d[6],d[7],d[8]}};
            triIdx[i] = i;
        }
        nodes.reserve(nTri * 2);
        buildNode(0, nTri);
    }

    // Returns true if segment (origin → target) is blocked by any triangle.
    // Ray: P(t) = origin + t*(target-origin), t in [0,1].
    bool isOccluded(const Vec3& origin, const Vec3& target) const {
        if (nodes.empty()) return false;
        Vec3 dir = target - origin;
        if (dir.length() < 1e-12) return false;
        Vec3 invD = {1.0/dir.x, 1.0/dir.y, 1.0/dir.z};
        return queryOccluded(0, origin, dir, invD, 1.0 - 1e-6);
    }

    // Returns distance (in dir-vector units) to first triangle hit in (0, maxT).
    // Returns maxT if nothing hit — caller uses that as "open sky" sentinel.
    // Example: dir = unit vector, maxT = maxRange (metres) → returns metres to hit.
    double firstHitT(const Vec3& origin, const Vec3& dir, double maxT) const {
        if (nodes.empty()) return maxT;
        Vec3 invD = {1.0/dir.x, 1.0/dir.y, 1.0/dir.z};
        double hitT = maxT;
        queryFirstHit(0, origin, dir, invD, hitT);
        return hitT;
    }

private:
    int buildNode(int start, int count) {
        int idx = (int)nodes.size();
        nodes.push_back({});
        BVHNode& node = nodes[idx];
        node.triStart = start; node.triCount = count;
        // Compute AABB
        for (int i = start; i < start+count; ++i) {
            auto& t = tris[triIdx[i]];
            node.box.expand(t.v0); node.box.expand(t.v1); node.box.expand(t.v2);
        }
        if (count <= 4) return idx; // leaf
        // Split on longest axis at median centroid
        Vec3 ext = node.box.mx - node.box.mn;
        int axis = (ext.x > ext.y && ext.x > ext.z) ? 0 : (ext.y > ext.z ? 1 : 2);
        auto axisVal = [&](int i) {
            Vec3 c = tris[triIdx[i]].centroid();
            return axis==0 ? c.x : (axis==1 ? c.y : c.z);
        };
        std::sort(triIdx.begin()+start, triIdx.begin()+start+count,
                  [&](int a, int b){ return axisVal(a) < axisVal(b); });
        int mid = start + count/2;
        int lc = buildNode(start, mid-start);
        int rc = buildNode(mid, count-(mid-start));
        nodes[idx].left = lc; nodes[idx].right = rc;
        nodes[idx].triCount = 0; // internal
        return idx;
    }

    // Occlusion query (any hit → return true immediately)
    bool queryOccluded(int idx, const Vec3& ro, const Vec3& dir, const Vec3& invD, double tmax) const {
        const BVHNode& n = nodes[idx];
        if (!n.box.intersectRay(ro, invD, tmax)) return false;
        if (n.triCount > 0) { // leaf
            for (int i = n.triStart; i < n.triStart+n.triCount; ++i)
                if (mollerBool(ro, dir, tris[triIdx[i]], tmax)) return true;
            return false;
        }
        return queryOccluded(n.left, ro, dir, invD, tmax) ||
               queryOccluded(n.right, ro, dir, invD, tmax);
    }

    // First-hit query (find minimum t; tmax shrinks as closer hits are found)
    void queryFirstHit(int idx, const Vec3& ro, const Vec3& dir, const Vec3& invD, double& tmax) const {
        const BVHNode& n = nodes[idx];
        if (!n.box.intersectRay(ro, invD, tmax)) return;
        if (n.triCount > 0) { // leaf
            for (int i = n.triStart; i < n.triStart + n.triCount; ++i) {
                double t = mollerT(ro, dir, tris[triIdx[i]]);
                if (t < tmax) tmax = t;
            }
            return;
        }
        queryFirstHit(n.left,  ro, dir, invD, tmax);
        queryFirstHit(n.right, ro, dir, invD, tmax);
    }

    // Möller–Trumbore: returns bool (any-hit for occlusion test)
    static bool mollerBool(const Vec3& ro, const Vec3& rd, const Triangle& tri, double tmax) {
        const double EPS = 1e-8;
        Vec3 e1 = tri.v1 - tri.v0, e2 = tri.v2 - tri.v0;
        Vec3 h = rd.cross(e2);
        double a = e1.dot(h);
        if (std::fabs(a) < EPS) return false;
        double f = 1.0 / a;
        Vec3 s = ro - tri.v0;
        double u = f * s.dot(h);
        if (u < 0 || u > 1) return false;
        Vec3 q = s.cross(e1);
        double v = f * rd.dot(q);
        if (v < 0 || u + v > 1) return false;
        double t = f * e2.dot(q);
        return t > 1e-6 && t < tmax;
    }

    // Möller–Trumbore: returns parametric t of intersection, or 1e18 if none
    static double mollerT(const Vec3& ro, const Vec3& rd, const Triangle& tri) {
        const double EPS = 1e-8;
        Vec3 e1 = tri.v1 - tri.v0, e2 = tri.v2 - tri.v0;
        Vec3 h = rd.cross(e2);
        double a = e1.dot(h);
        if (std::fabs(a) < EPS) return 1e18;
        double f = 1.0 / a;
        Vec3 s = ro - tri.v0;
        double u = f * s.dot(h);
        if (u < 0.0 || u > 1.0) return 1e18;
        Vec3 q = s.cross(e1);
        double v = f * rd.dot(q);
        if (v < 0.0 || u + v > 1.0) return 1e18;
        double t = f * e2.dot(q);
        return (t > 1e-6) ? t : 1e18;
    }
};
