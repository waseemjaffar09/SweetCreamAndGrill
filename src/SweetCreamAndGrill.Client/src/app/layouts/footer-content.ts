export interface FooterLink {label:string;destination:string;active:boolean;order:number}
export const platforms=['Facebook','Instagram','TikTok','WhatsApp'] as const;
export const visibility=['Branding','Quick links','Contact','Opening hours','Social media','Copyright'] as const;
export interface FooterContent {tagline:string;description:string;copyright:string;privacy:string;terms:string;social:Record<typeof platforms[number],string>;show:Record<typeof visibility[number],boolean>;links:FooterLink[]}
export function footerDefaults():FooterContent{return {tagline:'',description:'',copyright:'',privacy:'',terms:'',social:{Facebook:'',Instagram:'',TikTok:'',WhatsApp:''},show:{Branding:true,'Quick links':true,Contact:true,'Opening hours':true,'Social media':true,Copyright:true},links:[{label:'Our Menu',destination:'/menu',active:true,order:1},{label:'My Account',destination:'/account',active:true,order:2},{label:'My Orders',destination:'/account/orders',active:true,order:3}]};}
export function externalUrl(v:string){if(!v.startsWith('https://')||/[\s\\]/.test(v))return false;try{const url=new URL(v);return !!url.hostname&&!url.username&&!url.password;}catch{return false;}}
export function footerUrl(v:string){return ['/menu','/account','/account/orders','/cart'].includes(v)||externalUrl(v);}
