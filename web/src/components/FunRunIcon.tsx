import type { SVGProps } from 'react';

// The FunRun runner with his spear, from the mod's icon (ValheimFunRunMod/FunRun/Package/icon.svg) without its tile
// and text. The body takes the current colour; the spear is white with a dark edge so it reads on any background.
const BODY = 'm 152.1,158 -4.91,-19.35 c -1.63,-6.43 -5,-12.28 -9.73,-16.93 l -11.26,-11.08 m 62.9,-47.36 c -15.07,16.96 -28.45,14.38 -37,7.97 -0.96,-0.77 -1.83,-1.64 -2.6,-2.6 -3.05,-3.64 -4.58,-5.47 -6.07,-6.16 -1.49,-0.7 -3.35,-0.7 -7.09,-0.7 -2.41,0 -4.82,0 -6.44,0.02 -25.62,0.3 -37,8.75 -44.4,23.32 m 44.4,-23.32 -9.4,14.5 c -5.16,7.96 -4.43,11.94 -4.53,16.13 -0.04,1.86 1.77,3.41 -2.4,5.46 4.3,-26.68 5.18,6.87 12.63,12.74 M 137.66,76.23 126.2,110.66 m -55.5,23.16 5.02,1.2 c 12.79,3.03 26.08,-2.78 31.98,-14';
const SHAFT = 'M 116,134.9 69.9,47.06';
const TIP = 'm 69.9,47.06 0.37,-9.99 -9.32,-7.03 0.52,11.69 z';

export default function FunRunIcon(props: SVGProps<SVGSVGElement>) {
  return (
    <svg xmlns="http://www.w3.org/2000/svg" width={18} height={18} viewBox="36 10 168 168" aria-hidden="true" {...props}>
      <path d={BODY} fill="none" stroke="currentColor" strokeWidth={20} strokeLinecap="round" strokeLinejoin="round" />
      <circle cx={150.7} cy={35.07} r={17.4} fill="currentColor" />
      <g transform="rotate(151.6,90.89,94.85)">
        <path d={SHAFT} stroke="#0d1117" strokeWidth={16} strokeLinecap="round" />
        <path d={TIP} fill="#0d1117" stroke="#0d1117" strokeWidth={9} strokeLinejoin="round" />
        <path d={SHAFT} stroke="#fff" strokeWidth={7} strokeLinecap="round" />
        <path d={TIP} fill="#fff" stroke="#fff" strokeWidth={2.2} strokeLinejoin="round" />
      </g>
      <circle cx={83.99} cy={87.56} r={10.4} fill="currentColor" />
    </svg>
  );
}
