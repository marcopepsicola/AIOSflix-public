import json, os, random
out = "src/AIOSflix.Tv/res/demo"
os.makedirs(out + "/metas", exist_ok=True)
names = ["Ember","Willow","Orion","Juniper","Sable","Marlow","Rowan"]
profiles = [{"id": f"demo-p{i+1}", "uuid": f"demo-uuid-{i+1}", "label": n, "alias": None, "needsRelink": False,
             "createdAt": 1700000000000+i, "updatedAt": 1700000000000+i} for i, n in enumerate(names)]
json.dump(profiles, open(out+"/profiles.json","w"), indent=1)
cats = [("demo-trending","Trending Now","movie"),("demo-new","New Releases","series"),("demo-drama","Quiet Dramas","movie"),
        ("demo-scifi","Strange Futures","series"),("demo-comedy","Light Laughs","movie"),("demo-docs","True Stories","series"),
        ("demo-channels","Live Channels","channel"),  # keeps the random draws of the others; type channel shows the 4th tab (HomeText.FourthTabLabel)
        ("demo-top10","Top 10 TV Shows","series"),
        ("demo-top10m","Top 10 Movies","movie")]  # last: keep the draws of the others; the names make them the Top 10 row (PageMap); only 10 items each
json.dump([{"type":t,"id":i,"name":n,"extra":[{"name":"skip"}]} for i,n,t in cats], open(out+"/catalogs.json","w"), indent=1)
adj = ["Glass","Silent","Copper","Northern","Hollow","Golden","Paper","Midnight","Wandering","Crimson","Velvet","Distant","Iron","Hidden","Last"]
noun = ["Orchard","Harbor","Lantern","Signal","Garden","Archive","Compass","Winter","Bridge","Kingdom","Letters","Tide","Station","Mirror","Summer"]
genres = ["Drama","Comedy","Sci-Fi","Documentary","Thriller","Adventure","Mystery","Romance","Fantasy","Family"]
rnd = random.Random(7)
used=set(); n=0
for ci,(cid,cname,typ) in enumerate(cats):
    metas=[]
    for k in range(10 if cid.startswith("demo-top10") else 15):
        n+=1
        while True:
            title=f"The {rnd.choice(adj)} {rnd.choice(noun)}"
            if title not in used: used.add(title); break
        mid=f"demo-{n:03d}"
        g=rnd.sample(genres,2)
        m={"id":mid,"type":typ,"name":title,"genres":g,"imdbRating":f"{rnd.uniform(5.5,9.2):.1f}",
           "poster":f"res/demo/img/{mid}.png","background":f"res/demo/img/{mid}-bg.png","posterShape":"poster",
           "description":f"An original {g[0].lower()} tale: {title} follows a small town through one unusual season."}
        if typ=="movie":
            m["releaseInfo"]=str(rnd.randint(1998,2025)); m["runtime"]=f"{rnd.randint(80,160)} min"
        elif typ=="channel":
            m["releaseInfo"]="Live"; m["runtime"]="24/7"
        else:
            y=rnd.randint(2008,2024); s=rnd.randint(1,6)
            m["releaseInfo"]=f"{y}-{y+s}"; m["runtime"]=f"{s} Season{'s' if s>1 else ''}"
        if typ=="series":
            m["videos"]=[{"id":f"{mid}:{se}:{ep}","season":se,"episode":ep,"title":f"Episode {ep}",
                          "released":f"{2020+se}-0{ep}-01T00:00:00.000Z","thumbnail":f"res/demo/img/{mid}-bg.png",
                          "overview":f"Season {se}, episode {ep} of {title}."} for se in (1,2) for ep in (1,2,3)]
        # demo-only extras (MetaPreview.Badges/Quote/Rank): drawn from their own Random so the other fields keep their values
        x=random.Random(n*31)
        if x.random()<0.45: m["logo"]=f"res/demo/img/{mid}-logo.png"
        bd=[]
        if x.random()<0.35: bd.append("New Season" if typ=="series" else "Recently Added")
        if bd: m["badges"]=bd
        if cid.startswith("demo-top10"): m["rank"]=k+1
        elif x.random()<0.2: m["rank"]=x.randint(1,10)
        if x.random()<0.3: m["quote"]='"'+x.choice(["Tender and hilarious","Quietly gripping","A joy to watch","Wonderfully strange"])+'" - '+x.choice(["Le Matin","The Courier","Daily Post"])
        metas.append(m)
    json.dump({"metas":metas}, open(f"{out}/metas/{cid}.json","w"), indent=1)

# One stream list served for every demo video, and one synthetic subtitle (no real content).
streams=[("HLS test stream (Mux)","https://test-streams.mux.dev/x36xhzz/x36xhzz.m3u8"),
         ("HLS test stream (Apple fMP4)","https://devstreaming-cdn.apple.com/videos/streaming/examples/img_bipbop_adv_example_fmp4/master.m3u8"),
         ("MP4 test clip (Big Buck Bunny)","https://test-videos.co.uk/vids/bigbuckbunny/mp4/h264/720/Big_Buck_Bunny_720_10s_1MB.mp4")]
json.dump({"streams":[{"name":n,"description":"Demo stream","url":u} for n,u in streams]}, open(out+"/streams.json","w"), indent=1)
os.makedirs(out+"/subs", exist_ok=True)
cues=["This is a demo subtitle.","It is synthetic text.","Nothing here is real."]
with open(out+"/subs/demo.srt","w",newline="\n") as f:
    for i,c in enumerate(cues):
        f.write(f"{i+1}\n00:00:{i*3+1:02d},000 --> 00:00:{i*3+3:02d},000\n{c}\n\n")
