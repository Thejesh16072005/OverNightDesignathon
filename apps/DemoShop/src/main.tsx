import React, { useState } from 'react';
import { createRoot } from 'react-dom/client';
import './styles.css';

const products = [
  {name:'Nimbus Runner', category:'Performance footwear', price:128, color:'#b7a7ff', emoji:'👟'},
  {name:'Orbit Carryall', category:'Everyday bag', price:84, color:'#ffd08a', emoji:'🎒'},
  {name:'Pulse Watch', category:'Smart wellness', price:196, color:'#9ddbd2', emoji:'⌚'}
];

function App(){
  const [cart,setCart]=useState(0); const [query,setQuery]=useState(''); const [step,setStep]=useState<'shop'|'checkout'|'success'>('shop');
  const [selected,setSelected]=useState(0);
  if(step==='checkout') return <main className="checkout"><button className="back" onClick={()=>setStep('shop')}>← Back to shop</button><section><p className="eyebrow">SECURE CHECKOUT</p><h1>Almost yours.</h1><div className="checkout-grid"><div><label>Email address<input aria-label="Email address" placeholder="you@example.com" /></label><label>Delivery address<input aria-label="Delivery address" placeholder="Street and number" /></label><button className="pay" onClick={()=>setStep('success')}>Place order · ${products[selected].price}</button></div><aside><b>Order summary</b><div><span>{products[selected].emoji} {products[selected].name}</span><strong>${products[selected].price}</strong></div></aside></div></section></main>
  if(step==='success') return <main className="success"><div className="check">✓</div><h1>Order confirmed</h1><p>Thank you. Your order is on its way.</p><button onClick={()=>{setStep('shop');setCart(0)}}>Continue shopping</button></main>
  return <>
    <header><div className="brand">luma<span>•</span></div><nav><button>New in</button><button>Women</button><button>Men</button><button>Objects</button></nav><div className="actions"><input aria-label="Search products" value={query} onChange={e=>setQuery(e.target.value)} placeholder="Search"/><button className="bag" aria-label={`Bag, ${cart} items`}>Bag <b aria-hidden="true">{cart}</b></button></div></header>
    <main><section className="hero"><div><p className="eyebrow">THE WEEKEND EDIT</p><h1>Move through<br/>your <em>world.</em></h1><p className="lede">Thoughtfully made essentials for wherever the day takes you.</p><button onClick={()=>document.querySelector('.shop')?.scrollIntoView({behavior:'smooth'})}>Explore collection →</button></div><div className="hero-art"><div className="sun"></div><div className="shoe">👟</div></div></section>
    <section className="shop"><div className="section-head"><div><p className="eyebrow">CURATED FOR YOU</p><h2>New discoveries</h2></div><button>View all</button></div><div className="grid">{products.filter(p=>p.name.toLowerCase().includes(query.toLowerCase())).map((p,i)=><article key={p.name}><div className="product" style={{background:p.color}}><button className="heart" aria-label={`Save ${p.name}`}>♡</button><span>{p.emoji}</span></div><div className="product-info"><div><h3>{p.name}</h3><p>{p.category}</p></div><strong>${p.price}</strong></div><button className="add" onClick={()=>{setCart(cart+1);setSelected(i)}}>Add to bag</button></article>)}</div></section></main>
    <footer><span>Cart: {cart}</span>{cart>0&&<button onClick={()=>setStep('checkout')}>Review checkout</button>}</footer>
  </>
}
createRoot(document.getElementById('root')!).render(<React.StrictMode><App/></React.StrictMode>)
