// A layered version of the 64-unit Flared mark, with independent specular edges.
export default function Artwork() {
  const flame =
    "M27 62C6 56 4 38 15 25L14 36C28 25 33 14 31 2C44 10 47 23 43 32L53 21C63 42 53 59 37 62C46 53 43 44 36 36C35 46 22 49 27 62Z";
  return (
    <svg className="art" aria-hidden="true" viewBox="0 0 800 580" fill="none">
      <defs>
        <linearGradient id="strand">
          <stop stopColor="#5836ef" stopOpacity="0" />
          <stop offset=".36" stopColor="#6152ff" />
          <stop offset=".6" stopColor="#be77ff" />
          <stop offset=".85" stopColor="#8152ff" />
          <stop offset="1" stopColor="#5037D0" stopOpacity=".1" />
        </linearGradient>
        <linearGradient id="fire" x1=".15" x2=".78" y2="1">
          <stop stopColor="#fff4ff" />
          <stop offset=".22" stopColor="#c49bff" />
          <stop offset=".45" stopColor="#8151ff" />
          <stop offset=".8" stopColor="#4826fd" />
          <stop offset="1" stopColor="#a271ff" />
        </linearGradient>
        <linearGradient id="facet" x1="0" x2=".95" y2=".54">
          <stop stopColor="#f7cfff" />
          <stop offset=".31" stopColor="#b37bff" />
          <stop offset=".7" stopColor="#7944ff" />
          <stop offset="1" stopColor="#3416c5" />
        </linearGradient>
        <linearGradient id="hot" x1=".65" y1="0" x2=".4" y2="1">
          <stop stopColor="#e9c3ff" />
          <stop offset=".47" stopColor="#9b65ff" />
          <stop offset=".84" stopColor="#5930ff" />
          <stop offset="1" stopColor="#c8aaff" />
        </linearGradient>
        <linearGradient id="edge">
          <stop stopColor="#9065ff" />
          <stop offset=".46" stopColor="white" />
          <stop offset="1" stopColor="#d6abff" />
        </linearGradient>
        <radialGradient id="halo">
          <stop stopColor="#5522ff" stopOpacity=".7" />
          <stop offset=".52" stopColor="#5224da" stopOpacity=".22" />
          <stop offset="1" stopColor="#5c2ae3" stopOpacity="0" />
        </radialGradient>
        <filter id="blur" x="-100%" y="-100%" width="300%" height="300%">
          <feGaussianBlur stdDeviation="3.4" />
        </filter>
      </defs>
      <ellipse cx="391" cy="308" rx="383" ry="290" fill="url(#halo)" />
      <g stroke="url(#strand)">
        {Array.from({ length: 44 }, (_, i) => (
          <path
            key={i}
            opacity={0.12 + 0.3 * Math.sin((i / 44) * Math.PI)}
            strokeWidth=".95"
            d={`M-70 ${360 + i * 3} C160 ${290 + i * 6} 173 ${510 - i * 3} 377 ${421 + i * 1.1} S615 ${137 + i * 5} 880 ${219 + i * 3}`}
          />
        ))}
      </g>
      {Array.from({ length: 95 }, (_, i) => (
        <circle
          key={i}
          cx={106 + ((i * 317) % 580)}
          cy={70 + ((i * i * 37) % 441)}
          r={i % 8 === 0 ? 1.65 : 0.8}
          opacity={0.15 + (i % 13) * 0.045}
          fill="#b89aff"
        />
      ))}
      <g className="emblem">
        <g transform="translate(201 57) scale(5.65)">
          <path d={flame} fill="#7745ff" filter="url(#blur)" />
          <path
            d={flame}
            fill="url(#fire)"
            stroke="url(#edge)"
            strokeWidth=".34"
          />
          <path
            d="M31 2C42 21 16 30 14 43C13 51 19 59 27 62C19 45 53 33 31 2Z"
            fill="url(#facet)"
          />
          <path
            d="M27 62C-1 44 49 32 31 2C36 19 12 31 12 43Q11 55 27 62Z"
            fill="url(#hot)"
          />
          <path
            d="M31 2C40 23 10 28 13 47"
            stroke="url(#edge)"
            strokeWidth=".33"
          />
          <path
            d="M53 21C56 40 45 39 37 62C53 55 63 43 53 21Z"
            fill="url(#facet)"
          />
          <path
            d="M53 21C52 34 41 35 42 46Q44 54 37 62C49 53 56 33 53 21Z"
            fill="url(#hot)"
          />
          <path
            d="M53 21Q55 41 37 62M36 36C35 46 22 49 27 62"
            stroke="url(#edge)"
            strokeWidth=".34"
          />
        </g>
      </g>
      <ellipse cx="387" cy="469" rx="148" ry="19" fill="url(#halo)" />
    </svg>
  );
}
