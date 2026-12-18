using System;
internal static class Budget {
    public static bool Valid(double x){return x>0 && !double.IsInfinity(x);}
    public static int Batch(double stored,double cap,int threshold,double available,double capacity,double packet,double cost,out double bill){
        bill=0;
        if(!Valid(stored)||!Valid(cap)||stored>cap+0.001||!Valid(packet)||!Valid(cost)||!Valid(available)||!Valid(capacity))return 0;
        if(stored<Math.Min(cap,threshold))return 0;
        double spare=available-capacity*0.10;
        int n=(int)Math.Min(100,Math.Floor(stored));
        while(n>0){
            double ec=Math.Ceiling(n/packet)*cost;
            if(Valid(ec)&&ec<=spare){bill=ec;return n;}
            n--;
        }
        return 0;
    }
    public static bool Consistent(double current,double original,double snapshot){
        return current>=0 && current<=10000000 && original>=0 && snapshot>=0 && Math.Abs(original-snapshot)<0.0001;
    }
}
